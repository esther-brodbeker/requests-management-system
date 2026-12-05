using System.Net;
using Application.Requests;
using Domain.Enums;

namespace Api.Tests.Integration;

// GET /requests/summary is cached, and a status update must invalidate it.
public sealed class SummaryCacheTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Summary_reflects_a_status_update_made_after_it_was_cached()
    {
        var request = (await AddRequestsAsync(
            NewRequest(status: RequestStatus.New), NewRequest(status: RequestStatus.New)))[0];

        var before = await GetSummaryAsync();
        Assert.Equal(2, Count(before, RequestStatus.New));
        Assert.Equal(0, Count(before, RequestStatus.InProgress));

        Assert.Equal(HttpStatusCode.OK,
            (await PatchStatusAsync(request.Id, RequestStatus.InProgress, request.RowVersion)).StatusCode);

        // Within the 60-second expiration: only the invalidation can make this summary current.
        var after = await GetSummaryAsync();
        Assert.Equal(1, Count(after, RequestStatus.New));
        Assert.Equal(1, Count(after, RequestStatus.InProgress));
    }

    private async Task<RequestSummaryDto> GetSummaryAsync()
    {
        var response = await Client.GetAsync("/requests/summary");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadAsync<RequestSummaryDto>(response);
    }

    private static int Count(RequestSummaryDto summary, RequestStatus status) =>
        summary.ByStatus.Single(s => s.Status == status).Count;
}
