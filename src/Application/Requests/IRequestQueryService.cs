using Application.Common;

namespace Application.Requests;

// Read-side operations on requests. Implemented in Infrastructure against the database.
public interface IRequestQueryService
{
    Task<PagedResult<RequestDto>> GetRequestsAsync(RequestQueryParameters parameters, CancellationToken cancellationToken);

    Task<RequestSummaryDto> GetSummaryAsync(CancellationToken cancellationToken);

    // The status changes of a request, oldest first. Null if the request does not exist.
    Task<IReadOnlyList<StatusHistoryDto>?> GetHistoryAsync(int id, CancellationToken cancellationToken);
}
