using System.Diagnostics;
using Application.Requests;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Requests;

// Status updates with optimistic concurrency.
// The RowVersion the client sent is checked twice: here, to give a clear 409,
// and by SQL Server in the UPDATE itself, so two updates arriving together cannot both succeed.
public class RequestCommandService(
    AppDbContext dbContext, RequestSummaryCache summaryCache, ILogger<RequestCommandService> logger) : IRequestCommandService
{
    public async Task<UpdateStatusResult> UpdateStatusAsync(
        int id, UpdateStatusRequest input, CancellationToken cancellationToken)
    {
        var request = await dbContext.Requests.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        var oldStatus = request?.Status;
        var newStatus = input.Status!.Value;

        var failure = ApplyStatusChange(request, input.RowVersion!, newStatus, input.ChangedBy!.Trim(), DateTime.UtcNow);
        if (failure is not null)
        {
            // An expected answer to the client (404, 409, 400), not a server problem.
            logger.LogInformation("Status update of request {RequestId} to {NewStatus} rejected: {Outcome}",
                id, newStatus, failure.Outcome);
            return failure;
        }

        try
        {
            // One SaveChanges = one transaction: the UPDATE of the request and the INSERT of its history record
            // are saved together or not at all. EF Core adds "AND RowVersion = @original" to the UPDATE.
            // If another update was saved after this request was loaded, no row matches, EF Core throws,
            // and the history record is rolled back too.
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogWarning("Status update of request {RequestId} lost a concurrency race: another update was saved first", id);
            var current = await LoadCurrentAsync([id], cancellationToken);
            return current.TryGetValue(id, out var dto) ? UpdateStatusResult.Conflict(dto) : UpdateStatusResult.NotFound();
        }

        summaryCache.Invalidate();
        logger.LogInformation("Request {RequestId} status changed from {OldStatus} to {NewStatus}", id, oldStatus, newStatus);

        // After the UPDATE, EF Core reads back the new RowVersion set by SQL Server.
        return UpdateStatusResult.Updated(RequestMappings.Map(request!));
    }

    // Partial Success: each request gets its own result, and a failed request does not stop the others.
    public async Task<BulkUpdateStatusResponse> BulkUpdateStatusAsync(
        BulkUpdateStatusRequest input, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var items = input.Items!;
        var ids = items.Select(item => item.Id).ToList();

        // One query for all the requests, not one query per request.
        var requests = await dbContext.Requests
            .Where(r => ids.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        // Same checks, in the same order, as the single update. All changes in one Bulk share one time.
        var newStatus = input.Status!.Value;
        var changedBy = input.ChangedBy!.Trim();
        var changedAt = DateTime.UtcNow;
        var failures = new Dictionary<int, UpdateStatusResult>();
        var changed = new List<Request>();

        foreach (var item in items)
        {
            var request = requests.GetValueOrDefault(item.Id);
            var failure = ApplyStatusChange(request, item.RowVersion!, newStatus, changedBy, changedAt);
            if (failure is null)
            {
                changed.Add(request!);
            }
            else
            {
                failures[item.Id] = failure;
            }
        }

        var lostRace = await SaveChangedAsync(changed, cancellationToken);

        // "changed" now holds only the requests that were saved. One invalidation for the whole Bulk.
        if (changed.Count > 0)
        {
            summaryCache.Invalidate();
        }

        // The requests that lost the race get their current state, loaded in one query.
        if (lostRace.Count > 0)
        {
            logger.LogWarning(
                "Bulk status update: {LostRaceCount} requests lost a concurrency race and were removed from the save",
                lostRace.Count);

            var current = await LoadCurrentAsync(lostRace, cancellationToken);
            foreach (var id in lostRace)
            {
                failures[id] = current.TryGetValue(id, out var dto) ? UpdateStatusResult.Conflict(dto) : UpdateStatusResult.NotFound();
            }
        }

        var results = items
            .Select(item => BulkUpdateStatusItemResult.From(item.Id,
                failures.TryGetValue(item.Id, out var failure)
                    ? failure
                    : UpdateStatusResult.Updated(RequestMappings.Map(requests[item.Id]))))
            .ToList();

        // One summary line, not one line per request: the per-request details are in the response.
        var response = BulkUpdateStatusResponse.Create(results);
        logger.LogInformation(
            "Bulk status update to {NewStatus}: {Total} requests, {Succeeded} updated, {Failed} failed in {ElapsedMs} ms",
            newStatus, results.Count, response.Succeeded, response.Failed, stopwatch.ElapsedMilliseconds);

        return response;
    }

    // Applies the change to a loaded request. Returns null when the request was changed,
    // or the reason it cannot be changed. Order: not found, then outdated RowVersion, then the transition.
    // A client with old data is asked to reload instead of being told that a transition from an old status is not allowed.
    private static UpdateStatusResult? ApplyStatusChange(
        Request? request, string rowVersion, RequestStatus newStatus, string changedBy, DateTime changedAtUtc)
    {
        if (request is null)
        {
            return UpdateStatusResult.NotFound();
        }

        // The client's copy is outdated: someone changed the request after the client read it.
        var clientRowVersion = UpdateStatusRequest.DecodeRowVersion(rowVersion);
        if (clientRowVersion is null || !request.RowVersion.AsSpan().SequenceEqual(clientRowVersion))
        {
            return UpdateStatusResult.Conflict(RequestMappings.Map(request));
        }

        // On success, the request also gets a StatusHistory record with the same time as UpdatedAt.
        return request.TryChangeStatus(newStatus, changedBy, changedAtUtc)
            ? null
            : UpdateStatusResult.InvalidTransition(request.Status);
    }

    // Saves all changed requests in one SaveChanges: one transaction and one batch of commands.
    // If another update was saved in the meantime, SQL Server matches no row for that request, EF Core throws,
    // and the whole transaction is rolled back. EF Core reports only the first request that failed, so one
    // query then finds every request that changed since it was loaded. They are all removed from the save
    // (with their history records) in the same round, and the rest is saved again. Each round removes at least
    // one request, so the loop ends. Returns the ids of the requests that lost the race.
    private async Task<List<int>> SaveChangedAsync(List<Request> changed, CancellationToken cancellationToken)
    {
        var lostRace = new List<int>();

        while (changed.Count > 0)
        {
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
                break;
            }
            catch (DbUpdateConcurrencyException exception)
            {
                var failedIds = exception.Entries.Select(entry => entry.Entity).OfType<Request>().Select(r => r.Id).ToHashSet();
                if (failedIds.Count == 0)
                {
                    throw;
                }

                var ids = changed.Select(r => r.Id).ToList();
                var currentRowVersions = await dbContext.Requests.AsNoTracking()
                    .Where(r => ids.Contains(r.Id))
                    .Select(r => new { r.Id, r.RowVersion })
                    .ToDictionaryAsync(r => r.Id, r => r.RowVersion, cancellationToken);

                var outdated = changed
                    .Where(r => failedIds.Contains(r.Id)
                        || !currentRowVersions.TryGetValue(r.Id, out var current)
                        || !current.AsSpan().SequenceEqual(dbContext.Entry(r).Property(x => x.RowVersion).OriginalValue))
                    .ToList();

                foreach (var request in outdated)
                {
                    lostRace.Add(request.Id);
                    changed.Remove(request);
                    Detach(request);
                }
            }
        }

        return lostRace;
    }

    // Stops tracking a request and the history record added to it, so they are not saved.
    // Loops over a copy: detaching a record also removes it from request.StatusHistory.
    private void Detach(Request request)
    {
        foreach (var history in request.StatusHistory.ToList())
        {
            dbContext.Entry(history).State = EntityState.Detached;
        }

        dbContext.Entry(request).State = EntityState.Detached;
    }

    private Task<Dictionary<int, RequestDto>> LoadCurrentAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken) =>
        dbContext.Requests.AsNoTracking()
            .Where(r => ids.Contains(r.Id))
            .Select(RequestMappings.ToDto)
            .ToDictionaryAsync(dto => dto.Id, cancellationToken);
}
