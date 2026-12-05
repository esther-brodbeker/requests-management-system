using System.Net;
using System.Net.Http.Json;
using Application.Common;
using Application.Requests;

namespace Api.Tests.Integration;

// Shows that the infrastructure works end to end: data saved in SQL Server is returned by the API over HTTP.
public sealed class InfrastructureSmokeTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Get_requests_returns_the_requests_saved_in_the_test_database()
    {
        var saved = await AddRequestsAsync(
            NewRequest(title: "ראשונה", createdAt: new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc)),
            NewRequest(title: "שנייה", createdAt: new DateTime(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc)),
            NewRequest(title: "שלישית", createdAt: new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc)));

        var response = await Client.GetAsync("/requests");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedResult<RequestDto>>(Json);
        Assert.NotNull(page);
        Assert.Equal(3, page.TotalCount);

        // Newest first (the default sort), each with the RowVersion that SQL Server set.
        Assert.Equal(["שלישית", "שנייה", "ראשונה"], page.Items.Select(r => r.Title));
        Assert.All(page.Items, item =>
            Assert.Equal(Convert.ToBase64String(saved.Single(r => r.Id == item.Id).RowVersion), item.RowVersion));
    }
}
