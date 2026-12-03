using Application.Requests;
using Domain.Enums;

namespace Api.Tests.Requests;

public class RequestSummaryDtoTests
{
    [Fact]
    public void Create_CopiesAllCounts_AndTotalIsTheirSum()
    {
        var statusCounts = new Dictionary<RequestStatus, int>
        {
            [RequestStatus.New] = 10,
            [RequestStatus.InProgress] = 20,
            [RequestStatus.Waiting] = 30,
            [RequestStatus.Completed] = 40
        };
        var priorityCounts = new Dictionary<RequestPriority, int>
        {
            [RequestPriority.Low] = 25,
            [RequestPriority.Medium] = 50,
            [RequestPriority.High] = 25
        };

        var summary = RequestSummaryDto.Create(statusCounts, priorityCounts);

        Assert.Equal(100, summary.TotalCount);
        Assert.Equal([10, 20, 30, 40], summary.ByStatus.Select(item => item.Count));
        Assert.Equal([25, 50, 25], summary.ByPriority.Select(item => item.Count));
    }

    [Fact]
    public void Create_ListsMissingValues_WithZero()
    {
        var statusCounts = new Dictionary<RequestStatus, int> { [RequestStatus.Completed] = 7 };
        var priorityCounts = new Dictionary<RequestPriority, int> { [RequestPriority.High] = 7 };

        var summary = RequestSummaryDto.Create(statusCounts, priorityCounts);

        Assert.Equal(4, summary.ByStatus.Count);
        Assert.Equal(3, summary.ByPriority.Count);
        Assert.Equal(0, summary.ByStatus.Single(item => item.Status == RequestStatus.New).Count);
        Assert.Equal(7, summary.ByStatus.Single(item => item.Status == RequestStatus.Completed).Count);
        Assert.Equal(0, summary.ByPriority.Single(item => item.Priority == RequestPriority.Low).Count);
        Assert.Equal(7, summary.TotalCount);
    }

    [Fact]
    public void Create_OrdersValues_ByEnumOrder()
    {
        var statusCounts = new Dictionary<RequestStatus, int>
        {
            [RequestStatus.Completed] = 1,
            [RequestStatus.New] = 2,
            [RequestStatus.Waiting] = 3
        };
        var priorityCounts = new Dictionary<RequestPriority, int>
        {
            [RequestPriority.High] = 1,
            [RequestPriority.Low] = 2
        };

        var summary = RequestSummaryDto.Create(statusCounts, priorityCounts);

        Assert.Equal(
            [RequestStatus.New, RequestStatus.InProgress, RequestStatus.Waiting, RequestStatus.Completed],
            summary.ByStatus.Select(item => item.Status));
        Assert.Equal(
            [RequestPriority.Low, RequestPriority.Medium, RequestPriority.High],
            summary.ByPriority.Select(item => item.Priority));
    }

    [Fact]
    public void Create_WithNoRequests_ReturnsZeroForEveryValue()
    {
        var summary = RequestSummaryDto.Create(
            new Dictionary<RequestStatus, int>(), new Dictionary<RequestPriority, int>());

        Assert.Equal(0, summary.TotalCount);
        Assert.All(summary.ByStatus, item => Assert.Equal(0, item.Count));
        Assert.All(summary.ByPriority, item => Assert.Equal(0, item.Count));
        Assert.Equal(4, summary.ByStatus.Count);
        Assert.Equal(3, summary.ByPriority.Count);
    }
}
