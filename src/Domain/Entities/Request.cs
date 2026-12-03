using Domain.Enums;
using Domain.Requests;

namespace Domain.Entities;

public class Request
{
    // Column lengths, used by the database schema and by input validation.
    public const int TitleMaxLength = 200;
    public const int OrganizationNameMaxLength = 200;
    public const int AssignedToMaxLength = 100;

    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string OrganizationName { get; set; } = string.Empty;
    public RequestStatus Status { get; set; }
    public RequestPriority Priority { get; set; }
    public string? AssignedTo { get; set; }

    // Stored in UTC.
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Set by SQL Server on every insert and update. Used for optimistic concurrency.
    public byte[] RowVersion { get; set; } = [];

    public ICollection<StatusHistory> StatusHistory { get; set; } = new List<StatusHistory>();

    // Changes the status only if the transition is allowed (RequestStatusTransitions),
    // and records the change in StatusHistory, so a status never changes without an audit record.
    // Returns false and leaves the request unchanged otherwise.
    public bool TryChangeStatus(RequestStatus newStatus, string changedBy, DateTime changedAtUtc)
    {
        if (!RequestStatusTransitions.IsAllowed(Status, newStatus))
        {
            return false;
        }

        StatusHistory.Add(new StatusHistory
        {
            PreviousStatus = Status,
            NewStatus = newStatus,
            ChangedAt = changedAtUtc,
            ChangedBy = changedBy
        });

        Status = newStatus;
        UpdatedAt = changedAtUtc;
        return true;
    }
}
