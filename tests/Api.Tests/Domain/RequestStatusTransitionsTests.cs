using Domain.Enums;
using Domain.Requests;
using Infrastructure.Persistence.Seeding;

namespace Api.Tests.Domain;

public class RequestStatusTransitionsTests
{
    [Theory]
    [InlineData(RequestStatus.New, RequestStatus.InProgress)]
    [InlineData(RequestStatus.InProgress, RequestStatus.Waiting)]
    [InlineData(RequestStatus.InProgress, RequestStatus.Completed)]
    [InlineData(RequestStatus.Waiting, RequestStatus.InProgress)]
    public void AllowedTransition_IsAllowed(RequestStatus from, RequestStatus to)
    {
        Assert.True(RequestStatusTransitions.IsAllowed(from, to));
    }

    [Theory]
    [InlineData(RequestStatus.New, RequestStatus.New)]
    [InlineData(RequestStatus.New, RequestStatus.Waiting)]
    [InlineData(RequestStatus.New, RequestStatus.Completed)]
    [InlineData(RequestStatus.InProgress, RequestStatus.New)]
    [InlineData(RequestStatus.InProgress, RequestStatus.InProgress)]
    [InlineData(RequestStatus.Waiting, RequestStatus.New)]
    [InlineData(RequestStatus.Waiting, RequestStatus.Waiting)]
    [InlineData(RequestStatus.Waiting, RequestStatus.Completed)]
    [InlineData(RequestStatus.Completed, RequestStatus.New)]
    [InlineData(RequestStatus.Completed, RequestStatus.InProgress)]
    [InlineData(RequestStatus.Completed, RequestStatus.Waiting)]
    [InlineData(RequestStatus.Completed, RequestStatus.Completed)]
    public void OtherTransition_IsNotAllowed(RequestStatus from, RequestStatus to)
    {
        Assert.False(RequestStatusTransitions.IsAllowed(from, to));
    }

    [Fact]
    public void AllowedFrom_ReturnsExactlyTheTargetsOfEachStatus()
    {
        Assert.Equal([RequestStatus.InProgress], RequestStatusTransitions.AllowedFrom(RequestStatus.New));
        Assert.Equal([RequestStatus.Waiting, RequestStatus.Completed], RequestStatusTransitions.AllowedFrom(RequestStatus.InProgress));
        Assert.Equal([RequestStatus.InProgress], RequestStatusTransitions.AllowedFrom(RequestStatus.Waiting));
        Assert.Empty(RequestStatusTransitions.AllowedFrom(RequestStatus.Completed));
    }

    [Fact]
    public void UndefinedStatus_IsNeverAllowed()
    {
        var undefined = (RequestStatus)9;

        Assert.Empty(RequestStatusTransitions.AllowedFrom(undefined));
        Assert.All(Enum.GetValues<RequestStatus>(), status =>
        {
            Assert.False(RequestStatusTransitions.IsAllowed(undefined, status));
            Assert.False(RequestStatusTransitions.IsAllowed(status, undefined));
        });
    }

    // Guards future changes: a new status must be reachable from New and must lead to Completed.
    [Fact]
    public void EveryStatus_IsReachableFromNew_AndCanReachCompleted()
    {
        Assert.Equal(Enum.GetValues<RequestStatus>().ToHashSet(), Reachable(RequestStatus.New));
        Assert.All(Enum.GetValues<RequestStatus>(), status =>
            Assert.Contains(RequestStatus.Completed, Reachable(status)));
    }

    [Fact]
    public void AllowedFrom_CannotBeModified()
    {
        var targets = (ICollection<RequestStatus>)RequestStatusTransitions.AllowedFrom(RequestStatus.InProgress);

        Assert.Throws<NotSupportedException>(() => targets.Add(RequestStatus.New));
        Assert.Equal([RequestStatus.Waiting, RequestStatus.Completed], RequestStatusTransitions.AllowedFrom(RequestStatus.InProgress));
    }

    private static HashSet<RequestStatus> Reachable(RequestStatus start)
    {
        var reached = new HashSet<RequestStatus> { start };
        var pending = new Queue<RequestStatus>([start]);
        while (pending.TryDequeue(out var status))
        {
            foreach (var next in RequestStatusTransitions.AllowedFrom(status))
            {
                if (reached.Add(next))
                {
                    pending.Enqueue(next);
                }
            }
        }

        return reached;
    }

    [Fact]
    public void SeedData_History_FollowsTheAllowedTransitions()
    {
        var data = SeedDataGenerator.Generate(2_000);
        var historyByRequest = data.History.ToLookup(entry => entry.RequestId);

        foreach (var request in data.Requests)
        {
            var current = RequestStatus.New;
            foreach (var entry in historyByRequest[request.Id].OrderBy(entry => entry.Id))
            {
                Assert.Equal(current, entry.PreviousStatus);
                Assert.True(
                    RequestStatusTransitions.IsAllowed(entry.PreviousStatus, entry.NewStatus),
                    $"Request {request.Id}: {entry.PreviousStatus} -> {entry.NewStatus} is not allowed.");
                current = entry.NewStatus;
            }

            Assert.Equal(request.Status, current);
        }
    }
}
