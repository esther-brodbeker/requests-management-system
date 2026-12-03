using System.Text.Json.Serialization;
using Domain.Enums;

namespace Application.Requests;

// The result for one request in a Bulk update. Fields that do not apply to the outcome are left out of the JSON.
// Request: the updated request (Updated) or its current state (Conflict).
public sealed record BulkUpdateStatusItemResult(
    int Id,
    UpdateStatusOutcome Outcome,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RequestDto? Request,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RequestStatus? CurrentStatus,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<RequestStatus>? AllowedStatuses)
{
    public static BulkUpdateStatusItemResult From(int id, UpdateStatusResult result) =>
        new(id, result.Outcome, result.Request, result.CurrentStatus, result.AllowedStatuses);
}

// Response of POST /requests/bulk-status: one result per request, in the order they were sent.
public sealed record BulkUpdateStatusResponse(
    int Succeeded,
    int Failed,
    IReadOnlyList<BulkUpdateStatusItemResult> Results)
{
    public static BulkUpdateStatusResponse Create(IReadOnlyList<BulkUpdateStatusItemResult> results)
    {
        var succeeded = results.Count(result => result.Outcome == UpdateStatusOutcome.Updated);
        return new BulkUpdateStatusResponse(succeeded, results.Count - succeeded, results);
    }
}
