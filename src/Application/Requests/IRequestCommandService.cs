namespace Application.Requests;

// Write-side operations on requests. Implemented in Infrastructure against the database.
public interface IRequestCommandService
{
    // The input is already validated (UpdateStatusRequest).
    Task<UpdateStatusResult> UpdateStatusAsync(int id, UpdateStatusRequest input, CancellationToken cancellationToken);
}
