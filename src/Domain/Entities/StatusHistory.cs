using Domain.Enums;

namespace Domain.Entities;

// Append-only audit record: rows are added, never updated or deleted.
public class StatusHistory
{
    // Column length, used by the database schema and by input validation.
    public const int ChangedByMaxLength = 100;

    public long Id { get; set; }
    public int RequestId { get; set; }
    public RequestStatus PreviousStatus { get; set; }
    public RequestStatus NewStatus { get; set; }

    // Stored in UTC.
    public DateTime ChangedAt { get; set; }
    public string ChangedBy { get; set; } = string.Empty;

    public Request Request { get; set; } = null!;
}
