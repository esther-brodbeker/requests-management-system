using System.Net;
using System.Net.Http.Json;
using Application.Requests;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests.Integration;

// POST /requests/bulk-status against SQL Server: Partial Success with a result per request.
public sealed class BulkStatusUpdateTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Bulk_update_returns_a_result_per_request_and_saves_only_the_valid_one()
    {
        var requests = await AddRequestsAsync(
            NewRequest(title: "תקינה", status: RequestStatus.New),
            NewRequest(title: "השתנתה בינתיים", status: RequestStatus.InProgress),
            NewRequest(title: "הושלמה", status: RequestStatus.Completed));
        var (valid, outdated, completed) = (requests[0], requests[1], requests[2]);
        var missingId = requests.Max(r => r.Id) + 1000;

        // Another user changes "outdated" after this client read it.
        Assert.Equal(HttpStatusCode.OK,
            (await PatchStatusAsync(outdated.Id, RequestStatus.Waiting, outdated.RowVersion)).StatusCode);

        var response = await Client.PostAsJsonAsync("/requests/bulk-status", new
        {
            status = RequestStatus.InProgress,
            changedBy = "בודקת Bulk",
            items = new[]
            {
                new { id = valid.Id, rowVersion = Convert.ToBase64String(valid.RowVersion) },
                new { id = missingId, rowVersion = Convert.ToBase64String(valid.RowVersion) },
                new { id = outdated.Id, rowVersion = Convert.ToBase64String(outdated.RowVersion) },
                new { id = completed.Id, rowVersion = Convert.ToBase64String(completed.RowVersion) }
            }
        }, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await ReadAsync<BulkUpdateStatusResponse>(response);
        Assert.Equal(1, result.Succeeded);
        Assert.Equal(3, result.Failed);

        // One result per request, in the order they were sent.
        Assert.Equal([valid.Id, missingId, outdated.Id, completed.Id], result.Results.Select(r => r.Id));
        Assert.Equal(
            [UpdateStatusOutcome.Updated, UpdateStatusOutcome.NotFound, UpdateStatusOutcome.Conflict, UpdateStatusOutcome.InvalidTransition],
            result.Results.Select(r => r.Outcome));
        Assert.Equal(RequestStatus.Waiting, result.Results[2].Request?.Status);
        Assert.Equal(RequestStatus.Completed, result.Results[3].CurrentStatus);

        // Only the valid request changed, and only it got a history record from the Bulk.
        var saved = await QueryAsync(db => db.Requests.AsNoTracking().ToDictionaryAsync(r => r.Id));
        Assert.Equal(RequestStatus.InProgress, saved[valid.Id].Status);
        Assert.Equal(RequestStatus.Waiting, saved[outdated.Id].Status);
        Assert.Equal(RequestStatus.Completed, saved[completed.Id].Status);

        var bulkRecords = await QueryAsync(db =>
            db.StatusHistory.AsNoTracking().Where(h => h.ChangedBy == "בודקת Bulk").Select(h => h.RequestId).ToListAsync());
        Assert.Equal([valid.Id], bulkRecords);
    }
}
