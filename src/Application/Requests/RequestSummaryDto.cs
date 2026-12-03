using Domain.Enums;

namespace Application.Requests;

public sealed record StatusCountDto(RequestStatus Status, int Count);

public sealed record PriorityCountDto(RequestPriority Priority, int Count);

// Request counts by status and by priority, over all requests.
public sealed record RequestSummaryDto(
    int TotalCount,
    IReadOnlyList<StatusCountDto> ByStatus,
    IReadOnlyList<PriorityCountDto> ByPriority)
{
    // GROUP BY returns only values that have requests. Every enum value is listed here,
    // with 0 when missing, in enum order, so clients always get the same shape.
    public static RequestSummaryDto Create(
        IReadOnlyDictionary<RequestStatus, int> statusCounts,
        IReadOnlyDictionary<RequestPriority, int> priorityCounts)
    {
        var byStatus = Enum.GetValues<RequestStatus>()
            .Select(status => new StatusCountDto(status, statusCounts.GetValueOrDefault(status)))
            .ToList();

        var byPriority = Enum.GetValues<RequestPriority>()
            .Select(priority => new PriorityCountDto(priority, priorityCounts.GetValueOrDefault(priority)))
            .ToList();

        return new RequestSummaryDto(byStatus.Sum(item => item.Count), byStatus, byPriority);
    }
}
