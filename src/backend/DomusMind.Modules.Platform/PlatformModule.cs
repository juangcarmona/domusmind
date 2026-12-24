using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace DomusMind.Modules.Platform;

/// <summary>Composition entry point of the Platform module (ADR-0023): the only public entry point of the implementation assembly.</summary>
public static class PlatformModule
{
    /// <summary>Registers the DbContext (schema "platform"), the queue, the LISTEN connection and the reaper.</summary>
    public static IServiceCollection AddPlatformModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.Configure<WorkQueueOptions>(configuration.GetSection(WorkQueueOptions.Section));
        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<PlatformDbContext>(options => PlatformPersistence.Configure(options, connectionString));
        services.AddScoped<WorkQueue>();
        services.AddSingleton<WorkSignal>();
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<WorkListener>(sp, connectionString ?? string.Empty));
        services.AddSingleton<IHostedService>(sp => sp.GetRequiredService<WorkListener>());
        services.AddSingleton<WorkLongPoll>();
        services.AddHostedService<WorkReaper>();
        return services;
    }

    /// <summary>Maps the household request routes and the agent API routes. The routes are added by the slice 3 Green step.</summary>
    public static IEndpointRouteBuilder MapPlatformEndpoints(this IEndpointRouteBuilder routes) => routes;

    /// <summary>Applies the module migrations. Run after the core and Languages migrations.</summary>
    public static async Task MigratePlatformAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
