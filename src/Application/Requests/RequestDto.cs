using Domain.Enums;

namespace Application.Requests;

// What the API returns for a request. Entities never leave the server.
public sealed record RequestDto(
    int Id,
    string Title,
    string OrganizationName,
    RequestStatus Status,
    RequestPriority Priority,
    string? AssignedTo,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    // Base64 of the database rowversion. The client sends it back when updating (optimistic concurrency).
    string RowVersion);
