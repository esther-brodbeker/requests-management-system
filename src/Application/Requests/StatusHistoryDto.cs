using System.Linq.Expressions;
using Domain.Entities;
using Domain.Enums;

namespace Application.Requests;

// One status change of a request, as returned by GET /requests/{id}/history.
public sealed record StatusHistoryDto(
    long Id,
    RequestStatus PreviousStatus,
    RequestStatus NewStatus,
    DateTime ChangedAt,
    string ChangedBy)
{
    // Written as an expression so EF Core translates it to SQL and selects only these columns.
    public static readonly Expression<Func<StatusHistory, StatusHistoryDto>> FromEntity = history =>
        new StatusHistoryDto(history.Id, history.PreviousStatus, history.NewStatus, history.ChangedAt, history.ChangedBy);
}
