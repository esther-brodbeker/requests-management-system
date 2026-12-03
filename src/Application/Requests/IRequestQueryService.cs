using Application.Common;

namespace Application.Requests;

// Read-side operations on requests. Implemented in Infrastructure against the database.
public interface IRequestQueryService
{
    Task<PagedResult<RequestDto>> GetRequestsAsync(RequestQueryParameters parameters, CancellationToken cancellationToken);

    Task<RequestSummaryDto> GetSummaryAsync(CancellationToken cancellationToken);
}
