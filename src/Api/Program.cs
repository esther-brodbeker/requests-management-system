using System.Text.Json.Serialization;
using Infrastructure;
using Infrastructure.Persistence.Seeding;

// "--seed" prepares the database (migrations + seed data) and exits without starting the web server.
const string SeedArgument = "--seed";
var runSeed = args.Contains(SeedArgument);

var builder = WebApplication.CreateBuilder(args.Where(arg => arg != SeedArgument).ToArray());

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
builder.Services.AddInfrastructure(connectionString);

// Every error response is ProblemDetails (RFC 9457) with a traceId.
builder.Services.AddProblemDetails();

builder.Services.AddControllers(options =>
        // Every required parameter and property is marked [Required] explicitly.
        // Without this, a JSON error adds a second, confusing error on the parameter name ("input").
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(options =>
    {
        // Enums are sent and received by name ("InProgress"), not by number.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());

        // Invalid JSON returns "The input was not valid." for the field, instead of messages
        // that show .NET type names and parser details.
        options.AllowInputFormatterExceptionMessages = false;
    });
builder.Services.AddOpenApi();

var app = builder.Build();

if (runSeed)
{
    // Ctrl+C cancels the seeding cleanly: the transaction is rolled back and nothing is saved.
    using var cancellation = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cancellation.Cancel();
    };

    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync(cancellation.Token);
    return;
}

// An unhandled exception returns a general 500 ProblemDetails in every environment: the exception
// is logged on the server with the traceId and never sent to the client.
// A request cancelled by the client is not logged as an error.
app.UseExceptionHandler();

// Adds a ProblemDetails body to error responses that have none, such as 404 for an unknown route and 405.
app.UseStatusCodePages();

// The OpenAPI document is published in Development only.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
