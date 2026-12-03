using Application.Requests;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Requests;

// Status updates with optimistic concurrency.
// The RowVersion the client sent is checked twice: here, to give a clear 409,
// and by SQL Server in the UPDATE itself, so two updates arriving together cannot both succeed.
public class RequestCommandService(AppDbContext dbContext) : IRequestCommandService
{
    public async Task<UpdateStatusResult> UpdateStatusAsync(
        int id, UpdateStatusRequest input, CancellationToken cancellationToken)
    {
        var request = await dbContext.Requests.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (request is null)
        {
            return UpdateStatusResult.NotFound();
        }

        // The client's copy is outdated: someone changed the request after the client read it.
        // Checked before the transition, so a client with old data is asked to reload
        // instead of being told that a transition from an old status is not allowed.
        var clientRowVersion = UpdateStatusRequest.DecodeRowVersion(input.RowVersion!);
        if (clientRowVersion is null || !request.RowVersion.AsSpan().SequenceEqual(clientRowVersion))
        {
            return UpdateStatusResult.Conflict(RequestMappings.Map(request));
        }

        if (!request.TryChangeStatus(input.Status!.Value, DateTime.UtcNow))
        {
            return UpdateStatusResult.InvalidTransition(request.Status);
        }

        try
        {
            // EF Core adds "AND RowVersion = @original" to the UPDATE.
            // If another update was saved after this request was loaded, no row matches and EF Core throws.
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            var current = await dbContext.Requests.AsNoTracking()
                .Where(r => r.Id == id)
                .Select(RequestMappings.ToDto)
                .FirstOrDefaultAsync(cancellationToken);

            return current is null ? UpdateStatusResult.NotFound() : UpdateStatusResult.Conflict(current);
        }

        // After the UPDATE, EF Core reads back the new RowVersion set by SQL Server.
        return UpdateStatusResult.Updated(RequestMappings.Map(request));
    }
}
