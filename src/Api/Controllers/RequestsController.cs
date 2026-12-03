using Application.Common;
using Application.Requests;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("requests")]
public class RequestsController(IRequestQueryService requestQueryService) : ControllerBase
{
    // GET /requests?status=InProgress&priority=High&sortBy=CreatedAt&sortDirection=Desc&page=1&pageSize=20
    // Invalid parameters return 400 ValidationProblemDetails automatically ([ApiController]).
    [HttpGet]
    [ProducesResponseType<PagedResult<RequestDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<RequestDto>>> GetRequests(
        [FromQuery] RequestQueryParameters parameters, CancellationToken cancellationToken)
    {
        return Ok(await requestQueryService.GetRequestsAsync(parameters, cancellationToken));
    }

    // GET /requests/summary: request counts by status and by priority.
    [HttpGet("summary")]
    [ProducesResponseType<RequestSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RequestSummaryDto>> GetSummary(CancellationToken cancellationToken)
    {
        return Ok(await requestQueryService.GetSummaryAsync(cancellationToken));
    }
}
