using Domain.Entities;
using Domain.Enums;

namespace Api.Tests.Domain;

public class RequestTests
{
    private const string ChangedBy = "דוד כהן";
    private static readonly DateTime CreatedAt = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ChangedAt = new(2026, 2, 1, 9, 30, 0, DateTimeKind.Utc);

    private static Request NewRequest(RequestStatus status) =>
        new() { Id = 1, Status = status, CreatedAt = CreatedAt, UpdatedAt = CreatedAt };

    [Fact]
    public void TryChangeStatus_AllowedTransition_ChangesStatusAndUpdatedAt()
    {
        var request = NewRequest(RequestStatus.InProgress);

        var changed = request.TryChangeStatus(RequestStatus.Completed, ChangedBy, ChangedAt);

        Assert.True(changed);
        Assert.Equal(RequestStatus.Completed, request.Status);
        Assert.Equal(ChangedAt, request.UpdatedAt);
    }

    [Fact]
    public void TryChangeStatus_AllowedTransition_AddsOneHistoryRecord()
    {
        var request = NewRequest(RequestStatus.InProgress);

        request.TryChangeStatus(RequestStatus.Waiting, ChangedBy, ChangedAt);

        var record = Assert.Single(request.StatusHistory);
        Assert.Equal(RequestStatus.InProgress, record.PreviousStatus);
        Assert.Equal(RequestStatus.Waiting, record.NewStatus);
        Assert.Equal(ChangedBy, record.ChangedBy);
        Assert.Equal(request.UpdatedAt, record.ChangedAt);
    }

    [Theory]
    [InlineData(RequestStatus.Completed, RequestStatus.New)]
    [InlineData(RequestStatus.New, RequestStatus.Completed)]
    [InlineData(RequestStatus.Waiting, RequestStatus.Waiting)]
    public void TryChangeStatus_NotAllowedTransition_LeavesRequestUnchanged_AndAddsNoHistory(
        RequestStatus from, RequestStatus to)
    {
        var request = NewRequest(from);

        var changed = request.TryChangeStatus(to, ChangedBy, ChangedAt);

        Assert.False(changed);
        Assert.Equal(from, request.Status);
        Assert.Equal(CreatedAt, request.UpdatedAt);
        Assert.Empty(request.StatusHistory);
    }
}
