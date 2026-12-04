using Application.Common;

namespace Application.Requests;

// Read-side operations on requests. Implemented in Infrastructure against the database.
public interface IRequestQueryService
{
    Task<PagedResult<RequestDto>> GetRequestsAsync(RequestQueryParameters parameters, CancellationToken cancellationToken);

    Task<RequestSummaryDto> GetSummaryAsync(CancellationToken cancellationToken);

    // The organization names that appear in requests, sorted. Used to pick an exact name for the filter.
    Task<IReadOnlyList<string>> GetOrganizationsAsync(CancellationToken cancellationToken);

    // The assignee names that appear in requests, sorted. Used to pick an exact name for the filter.
    Task<IReadOnlyList<string>> GetAssigneesAsync(CancellationToken cancellationToken);

    // The status changes of a request, newest first. Null if the request does not exist.
    Task<IReadOnlyList<StatusHistoryDto>?> GetHistoryAsync(int id, CancellationToken cancellationToken);
}
