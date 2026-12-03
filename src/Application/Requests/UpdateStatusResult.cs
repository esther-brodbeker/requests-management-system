using Domain.Enums;
using Domain.Requests;

namespace Application.Requests;

public enum UpdateStatusOutcome
{
    Updated,
    NotFound,
    Conflict,
    InvalidTransition
}

// The expected outcomes of a status update. The API maps each one to an HTTP status code.
// Request: the updated request (Updated) or its current state (Conflict).
public sealed record UpdateStatusResult(
    UpdateStatusOutcome Outcome,
    RequestDto? Request = null,
    RequestStatus? CurrentStatus = null,
    IReadOnlyList<RequestStatus>? AllowedStatuses = null)
{
    public static UpdateStatusResult Updated(RequestDto request) => new(UpdateStatusOutcome.Updated, request);

    public static UpdateStatusResult NotFound() => new(UpdateStatusOutcome.NotFound);

    public static UpdateStatusResult Conflict(RequestDto current) => new(UpdateStatusOutcome.Conflict, current);

    public static UpdateStatusResult InvalidTransition(RequestStatus currentStatus) =>
        new(UpdateStatusOutcome.InvalidTransition,
            CurrentStatus: currentStatus,
            AllowedStatuses: RequestStatusTransitions.AllowedFrom(currentStatus));
}
