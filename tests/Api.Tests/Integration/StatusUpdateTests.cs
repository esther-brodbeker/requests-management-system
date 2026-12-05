using System.Net;
using System.Text.Json;
using Application.Requests;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests.Integration;

// PATCH /requests/{id}/status against SQL Server: the saved state, the audit record and optimistic concurrency.
public sealed class StatusUpdateTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Valid_update_saves_status_UpdatedAt_RowVersion_and_one_history_record()
    {
        var request = (await AddRequestsAsync(NewRequest(status: RequestStatus.New)))[0];

        var response = await PatchStatusAsync(request.Id, RequestStatus.InProgress, request.RowVersion, "דנה");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await ReadAsync<RequestDto>(response);
        Assert.Equal(RequestStatus.InProgress, dto.Status);

        var saved = await QueryAsync(db => db.Requests.AsNoTracking().SingleAsync(r => r.Id == request.Id));
        var history = await QueryAsync(db => db.StatusHistory.AsNoTracking().Where(h => h.RequestId == request.Id).ToListAsync());

        Assert.Equal(RequestStatus.InProgress, saved.Status);
        Assert.True(saved.UpdatedAt > request.UpdatedAt);
        Assert.NotEqual(request.RowVersion, saved.RowVersion);
        Assert.Equal(Convert.ToBase64String(saved.RowVersion), dto.RowVersion);

        // Saved in the same transaction, with the same time as UpdatedAt.
        var record = Assert.Single(history);
        Assert.Equal(RequestStatus.New, record.PreviousStatus);
        Assert.Equal(RequestStatus.InProgress, record.NewStatus);
        Assert.Equal("דנה", record.ChangedBy);
        Assert.Equal(saved.UpdatedAt, record.ChangedAt);
    }

    [Fact]
    public async Task Update_with_an_outdated_RowVersion_returns_409_and_changes_nothing()
    {
        var request = (await AddRequestsAsync(NewRequest(status: RequestStatus.New)))[0];
        var first = await PatchStatusAsync(request.Id, RequestStatus.InProgress, request.RowVersion);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var afterFirst = await QueryAsync(db => db.Requests.AsNoTracking().SingleAsync(r => r.Id == request.Id));

        // A second user still holds the RowVersion from before the first update.
        var response = await PatchStatusAsync(request.Id, RequestStatus.InProgress, request.RowVersion);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var current = problem.RootElement.GetProperty("currentRequest").Deserialize<RequestDto>(Json)!;
        Assert.Equal(RequestStatus.InProgress, current.Status);
        Assert.Equal(Convert.ToBase64String(afterFirst.RowVersion), current.RowVersion);

        var saved = await QueryAsync(db => db.Requests.AsNoTracking().SingleAsync(r => r.Id == request.Id));
        Assert.Equal(afterFirst.RowVersion, saved.RowVersion);
        Assert.Equal(1, await QueryAsync(db => db.StatusHistory.CountAsync(h => h.RequestId == request.Id)));
    }

    [Fact]
    public async Task Two_concurrent_updates_with_the_same_RowVersion_only_one_succeeds()
    {
        var request = (await AddRequestsAsync(NewRequest(status: RequestStatus.InProgress)))[0];

        // Two users send their update at the same time, each from the same copy of the request.
        // Which one wins is not fixed, so the test checks the outcome, not the order.
        var responses = await Task.WhenAll(
            PatchStatusAsync(request.Id, RequestStatus.Waiting, request.RowVersion, "משתמש א"),
            PatchStatusAsync(request.Id, RequestStatus.Completed, request.RowVersion, "משתמש ב"));

        var codes = responses.Select(r => r.StatusCode).OrderBy(code => code).ToList();
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], codes);

        // No lost update: one change and one history record, matching the request that succeeded.
        var winner = await ReadAsync<RequestDto>(responses.Single(r => r.StatusCode == HttpStatusCode.OK));
        var saved = await QueryAsync(db => db.Requests.AsNoTracking().SingleAsync(r => r.Id == request.Id));
        var record = Assert.Single(await QueryAsync(db =>
            db.StatusHistory.AsNoTracking().Where(h => h.RequestId == request.Id).ToListAsync()));

        Assert.Equal(winner.Status, saved.Status);
        Assert.Equal(winner.Status, record.NewStatus);
    }
}
