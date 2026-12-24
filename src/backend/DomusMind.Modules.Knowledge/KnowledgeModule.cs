using DomusMind.Modules.Knowledge.Indexing;
using DomusMind.Modules.Knowledge.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DomusMind.Modules.Knowledge;

/// <summary>Composition entry point of the Knowledge module (ADR-0021, ADR-0023): the only public entry point of the implementation assembly.</summary>
public static class KnowledgeModule
{
    /// <summary>Registers the DbContext (schema "knowledge" in the core database).</summary>
    public static IServiceCollection AddKnowledgeModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<KnowledgeDbContext>(options => KnowledgePersistence.Configure(options, connectionString));
        services.AddScoped<PassageEmbedder>();
        services.AddScoped<PassageIndexer>();
        return services;
    }

    /// <summary>Maps the search endpoints (web and agent route group).</summary>
    public static IEndpointRouteBuilder MapKnowledgeEndpoints(this IEndpointRouteBuilder routes) => routes;

    /// <summary>Applies the module migrations. Run after the core, Languages and Platform migrations.</summary>
    public static async Task MigrateKnowledgeAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KnowledgeDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
