using System.Diagnostics;
using Application.Common;
using Application.Requests;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("requests")]
public class RequestsController(
    IRequestQueryService requestQueryService,
    IRequestCommandService requestCommandService) : ControllerBase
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

    // GET /requests/organizations: the organization names, sorted, for the organization filter.
    [HttpGet("organizations")]
    [ProducesResponseType<IReadOnlyList<string>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<string>>> GetOrganizations(CancellationToken cancellationToken)
    {
        return Ok(await requestQueryService.GetOrganizationsAsync(cancellationToken));
    }

    // GET /requests/assignees: the assignee names, sorted, for the assignee filter.
    [HttpGet("assignees")]
    [ProducesResponseType<IReadOnlyList<string>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<string>>> GetAssignees(CancellationToken cancellationToken)
    {
        return Ok(await requestQueryService.GetAssigneesAsync(cancellationToken));
    }

    // GET /requests/{id}/history: the status changes of a request, newest first.
    // An empty list means the request exists but was never changed.
    [HttpGet("{id:int}/history")]
    [ProducesResponseType<IReadOnlyList<StatusHistoryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<StatusHistoryDto>>> GetHistory(int id, CancellationToken cancellationToken)
    {
        var history = await requestQueryService.GetHistoryAsync(id, cancellationToken);
        return history is null ? RequestNotFound(id) : Ok(history);
    }

    // PATCH /requests/{id}/status with { "status": "Completed", "rowVersion": "<from the request>", "changedBy": "<user>" }
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType<RequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RequestDto>> UpdateStatus(
        int id, UpdateStatusRequest input, CancellationToken cancellationToken)
    {
        var result = await requestCommandService.UpdateStatusAsync(id, input, cancellationToken);

        return result.Outcome switch
        {
            UpdateStatusOutcome.Updated => Ok(result.Request),

            UpdateStatusOutcome.NotFound => RequestNotFound(id),

            UpdateStatusOutcome.Conflict => ProblemResult(StatusCodes.Status409Conflict,
                "The request was changed by someone else.",
                "Review the current request and try again.",
                ("currentRequest", result.Request)),

            UpdateStatusOutcome.InvalidTransition => ProblemResult(StatusCodes.Status400BadRequest,
                "Status change not allowed.",
                $"A request in status {result.CurrentStatus} cannot move to {input.Status}.",
                ("currentStatus", result.CurrentStatus),
                ("allowedStatuses", result.AllowedStatuses)),

            _ => throw new UnreachableException($"Unexpected outcome {result.Outcome}.")
        };
    }

    // POST /requests/bulk-status with { "status": "Completed", "changedBy": "<user>", "items": [{ "id": 1, "rowVersion": "..." }] }
    // 200 with a result per request (Partial Success). Invalid input returns 400 and nothing is updated.
    [HttpPost("bulk-status")]
    [ProducesResponseType<BulkUpdateStatusResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BulkUpdateStatusResponse>> BulkUpdateStatus(
        BulkUpdateStatusRequest input, CancellationToken cancellationToken)
    {
        return Ok(await requestCommandService.BulkUpdateStatusAsync(input, cancellationToken));
    }

    private ObjectResult RequestNotFound(int id) =>
        ProblemResult(StatusCodes.Status404NotFound, "Request not found.", $"No request exists with id {id}.");

    // ProblemDetails (RFC 9457) with extra fields the client can use, such as the current request.
    private ObjectResult ProblemResult(
        int statusCode, string title, string detail, params (string Name, object? Value)[] extensions)
    {
        var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, statusCode, title, detail: detail);
        foreach (var (name, value) in extensions)
        {
            problem.Extensions[name] = value;
        }

        return new ObjectResult(problem) { StatusCode = statusCode, ContentTypes = { "application/problem+json" } };
    }
}
