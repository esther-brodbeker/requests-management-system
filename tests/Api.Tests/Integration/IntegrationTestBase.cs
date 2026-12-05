using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Infrastructure.Requests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests.Integration;

// Base for tests that call the API over HTTP and check the database.
// Every test starts from empty tables and adds only the requests it needs, so it does not depend on other tests.
[Collection(IntegrationTestCollection.Name)]
[Trait("Category", "Integration")]
public abstract class IntegrationTestBase(ApiFactory factory) : IAsyncLifetime
{
    // The same JSON settings as the API: camelCase names and enums by name.
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected HttpClient Client { get; } = factory.CreateClient();

    // History first, because of its foreign key. The summary cache is a singleton shared by all tests,
    // so it is cleared too: a test must never get the summary of an earlier test.
    public async Task InitializeAsync()
    {
        await using var dbContext = factory.CreateDbContext();
        await dbContext.StatusHistory.ExecuteDeleteAsync();
        await dbContext.Requests.ExecuteDeleteAsync();
        factory.Services.GetRequiredService<RequestSummaryCache>().Invalidate();
    }

    public Task DisposeAsync()
    {
        Client.Dispose();
        return Task.CompletedTask;
    }

    // A request with default values. A test sets only what it checks.
    protected static Request NewRequest(
        string title = "פנייה לבדיקה",
        string organizationName = "ארגון בדיקה",
        RequestStatus status = RequestStatus.New,
        RequestPriority priority = RequestPriority.Medium,
        string? assignedTo = null,
        DateTime? createdAt = null)
    {
        var created = createdAt ?? new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc);
        return new Request
        {
            Title = title,
            OrganizationName = organizationName,
            Status = status,
            Priority = priority,
            AssignedTo = assignedTo,
            CreatedAt = created,
            UpdatedAt = created
        };
    }

    // Saved through EF Core, so SQL Server sets each Id and RowVersion, as for real data.
    protected async Task<List<Request>> AddRequestsAsync(params Request[] requests)
    {
        await using var dbContext = factory.CreateDbContext();
        dbContext.Requests.AddRange(requests);
        await dbContext.SaveChangesAsync();
        return [.. requests];
    }

    // PATCH /requests/{id}/status with the RowVersion the client holds.
    protected Task<HttpResponseMessage> PatchStatusAsync(
        int id, RequestStatus status, byte[] rowVersion, string changedBy = "בודקת") =>
        Client.PatchAsJsonAsync($"/requests/{id}/status",
            new { status, rowVersion = Convert.ToBase64String(rowVersion), changedBy }, Json);

    // Reads a response body, failing the test with the body text if it is not the expected JSON.
    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<T>(body, Json)
            ?? throw new InvalidOperationException($"Unexpected response body: {body}");
    }

    // Reads what is saved in the database, to check what an API call changed.
    protected async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var dbContext = factory.CreateDbContext();
        return await query(dbContext);
    }
}
