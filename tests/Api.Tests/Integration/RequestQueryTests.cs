using System.Net;
using System.Text.Json;
using Application.Common;
using Application.Requests;
using Domain.Enums;

namespace Api.Tests.Integration;

// GET /requests against SQL Server: filtering, sorting, paging, search and parameter validation.
public sealed class RequestQueryTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    private static DateTime Nov(int day) => new(2026, 11, day, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Combined_filter_sort_and_paging_run_on_the_server()
    {
        await AddRequestsAsync(
            // Match: InProgress, High, created in November.
            NewRequest(title: "Charlie", status: RequestStatus.InProgress, priority: RequestPriority.High, createdAt: Nov(3)),
            NewRequest(title: "Alpha", status: RequestStatus.InProgress, priority: RequestPriority.High, createdAt: Nov(10)),
            NewRequest(title: "Bravo", status: RequestStatus.InProgress, priority: RequestPriority.High, createdAt: Nov(20)),
            // Each misses one condition.
            NewRequest(title: "Aaron", status: RequestStatus.InProgress, priority: RequestPriority.High,
                createdAt: new DateTime(2026, 10, 31, 8, 0, 0, DateTimeKind.Utc)),
            NewRequest(title: "Abel", status: RequestStatus.InProgress, priority: RequestPriority.Low, createdAt: Nov(5)),
            NewRequest(title: "Adam", status: RequestStatus.New, priority: RequestPriority.High, createdAt: Nov(5)));

        var response = await Client.GetAsync(
            "/requests?status=InProgress&priority=High" +
            "&createdFrom=2026-11-01T00:00:00Z&createdTo=2026-11-30T23:59:59Z" +
            "&sortBy=Title&sortDirection=Asc&page=1&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await ReadAsync<PagedResult<RequestDto>>(response);

        // The count covers every match, not only the page.
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(["Alpha", "Bravo"], page.Items.Select(r => r.Title));
    }

    [Fact]
    public async Task Search_finds_text_in_title_and_organization_and_treats_wildcards_as_text()
    {
        await AddRequestsAsync(
            NewRequest(title: "בירור חשבונית", organizationName: "מאפיית הבוקר"),
            NewRequest(title: "תקלה במערכת", organizationName: "מאפיית השחר"),
            NewRequest(title: "הנחה של 50% ללקוח"),
            NewRequest(title: "הזמנה של 500 יחידות"),
            NewRequest(title: "קוד a_b"),
            NewRequest(title: "קוד axb"));

        Assert.Equal(["בירור חשבונית"], await SearchAsync("חשבונית"));
        Assert.Equal(["תקלה במערכת"], await SearchAsync("השחר"));

        // In SQL LIKE, % and _ match any text. Here they must match only themselves.
        Assert.Equal(["הנחה של 50% ללקוח"], await SearchAsync("50%"));
        Assert.Equal(["קוד a_b"], await SearchAsync("a_b"));
    }

    // The search compares binary for speed, so letter case is handled by lowering both sides.
    [Fact]
    public async Task Search_ignores_english_letter_case()
    {
        await AddRequestsAsync(
            NewRequest(title: "Invoice ABC", organizationName: "בדיקה"),
            NewRequest(title: "בירור", organizationName: "Acme Ltd"),
            NewRequest(title: "פנייה אחרת"));

        Assert.Equal(["Invoice ABC"], await SearchAsync("abc"));
        Assert.Equal(["Invoice ABC"], await SearchAsync("INVOICE"));
        Assert.Equal(["בירור"], await SearchAsync("aCME"));
    }

    [Theory]
    [InlineData("pageSize=500", "PageSize")]
    [InlineData("createdFrom=2026-12-01&createdTo=2026-11-01", "CreatedFrom")]
    [InlineData("status=Unknown", "Status")]
    public async Task Invalid_parameters_return_400_with_the_invalid_field(string query, string field)
    {
        var response = await Client.GetAsync($"/requests?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var fields = problem.RootElement.GetProperty("errors").EnumerateObject().Select(e => e.Name);
        Assert.Contains(fields, name => name.Equals(field, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<string[]> SearchAsync(string text)
    {
        var response = await Client.GetAsync($"/requests?search={Uri.EscapeDataString(text)}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await ReadAsync<PagedResult<RequestDto>>(response);
        return [.. page.Items.Select(r => r.Title)];
    }
}
