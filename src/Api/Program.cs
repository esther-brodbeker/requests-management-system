using System.Text.Json.Serialization;
using Infrastructure;
using Infrastructure.Persistence.Seeding;

// "--seed" prepares the database (migrations + seed data) and exits without starting the web server.
const string SeedArgument = "--seed";
var runSeed = args.Contains(SeedArgument);

var builder = WebApplication.CreateBuilder(args.Where(arg => arg != SeedArgument).ToArray());

// Add services to the container.

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
builder.Services.AddInfrastructure(connectionString);

// Enums are sent and received by name ("InProgress"), not by number.
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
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

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
