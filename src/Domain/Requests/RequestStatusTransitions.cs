using Domain.Enums;

namespace Domain.Requests;

// The allowed status changes of a request, defined once for every layer:
// New -> InProgress -> (Waiting -> InProgress) -> Completed. Completed is final.
// Changing a request to the status it already has is not a transition.
public static class RequestStatusTransitions
{
    private static readonly Dictionary<RequestStatus, IReadOnlyList<RequestStatus>> Allowed = new()
    {
        [RequestStatus.New] = [RequestStatus.InProgress],
        [RequestStatus.InProgress] = [RequestStatus.Waiting, RequestStatus.Completed],
        [RequestStatus.Waiting] = [RequestStatus.InProgress],
        [RequestStatus.Completed] = []
    };

    public static bool IsAllowed(RequestStatus from, RequestStatus to) => AllowedFrom(from).Contains(to);

    public static IReadOnlyList<RequestStatus> AllowedFrom(RequestStatus from) =>
        Allowed.TryGetValue(from, out var targets) ? targets : [];
}
