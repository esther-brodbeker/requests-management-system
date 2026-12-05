using Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests.Integration;

// Runs the real API (the same Program.cs, DI and middleware) in memory, against a separate test database.
// Shared by all integration tests: the database is created once per test run and deleted at the end.
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // LocalDB with Windows authentication, like development: no password in the code.
    // REQUESTS_TEST_CONNECTION replaces it, for example on a CI server or another SQL Server.
    public static readonly string ConnectionString =
        Environment.GetEnvironmentVariable("REQUESTS_TEST_CONNECTION")
        ?? @"Server=(localdb)\MSSQLLocalDB;Database=RequestsManagement_Tests;Trusted_Connection=True;TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Only appsettings.json applies: no OpenAPI and no SQL command logging from Development.
        builder.UseEnvironment("Testing");

        // Set before Program.cs reads it, so the API code does not change for the tests.
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
    }

    public AppDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options);

    // A clean database from the project's own migrations, so the migrations are tested on every run too.
    public async Task InitializeAsync()
    {
        await using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using (var dbContext = CreateDbContext())
        {
            await dbContext.Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
    }
}
