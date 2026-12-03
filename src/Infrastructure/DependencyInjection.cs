using Application.Requests;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Seeding;
using Infrastructure.Requests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        // AddDbContext registers AppDbContext as Scoped: one instance per HTTP request.
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<DatabaseSeeder>();
        services.AddScoped<IRequestQueryService, RequestQueryService>();
        services.AddScoped<IRequestCommandService, RequestCommandService>();

        // Singletons: the cache and its invalidation are shared by all requests.
        services.AddMemoryCache();
        services.AddSingleton<RequestSummaryCache>();
        return services;
    }
}
