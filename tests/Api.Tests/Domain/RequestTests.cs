using Domain.Entities;
using Domain.Enums;

namespace Api.Tests.Domain;

public class RequestTests
{
    private static readonly DateTime CreatedAt = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ChangedAt = new(2026, 2, 1, 9, 30, 0, DateTimeKind.Utc);

    private static Request NewRequest(RequestStatus status) =>
        new() { Id = 1, Status = status, CreatedAt = CreatedAt, UpdatedAt = CreatedAt };

    [Fact]
    public void TryChangeStatus_AllowedTransition_ChangesStatusAndUpdatedAt()
    {
        var request = NewRequest(RequestStatus.InProgress);

        var changed = request.TryChangeStatus(RequestStatus.Completed, ChangedAt);

        Assert.True(changed);
        Assert.Equal(RequestStatus.Completed, request.Status);
        Assert.Equal(ChangedAt, request.UpdatedAt);
    }

    [Theory]
    [InlineData(RequestStatus.Completed, RequestStatus.New)]
    [InlineData(RequestStatus.New, RequestStatus.Completed)]
    [InlineData(RequestStatus.Waiting, RequestStatus.Waiting)]
    public void TryChangeStatus_NotAllowedTransition_LeavesRequestUnchanged(RequestStatus from, RequestStatus to)
    {
        var request = NewRequest(from);

        var changed = request.TryChangeStatus(to, ChangedAt);

        Assert.False(changed);
        Assert.Equal(from, request.Status);
        Assert.Equal(CreatedAt, request.UpdatedAt);
    }
}
