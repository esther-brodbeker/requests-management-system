namespace Application.Requests;

// Write-side operations on requests. Implemented in Infrastructure against the database.
public interface IRequestCommandService
{
    // The input is already validated (UpdateStatusRequest).
    Task<UpdateStatusResult> UpdateStatusAsync(int id, UpdateStatusRequest input, CancellationToken cancellationToken);

    // Each request is processed on its own (Partial Success). The input is already validated (BulkUpdateStatusRequest).
    Task<BulkUpdateStatusResponse> BulkUpdateStatusAsync(BulkUpdateStatusRequest input, CancellationToken cancellationToken);
}
