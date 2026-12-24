using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Endpoints;
using DomusMind.Modules.Knowledge.Extraction;
using DomusMind.Modules.Knowledge.Indexing;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Search;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DomusMind.Modules.Knowledge;

/// <summary>Composition entry point of the Knowledge module (ADR-0021, ADR-0023): the only public entry point of the implementation assembly.</summary>
public static class KnowledgeModule
{
    /// <summary>
    /// Registers the DbContext (schema "knowledge" in the core database), search, indexing and the index worker. Owning modules
    /// register their <see cref="IPermittedVersionSource"/> and <see cref="IDocumentContentSource"/>; the embedding model is the
    /// core's local endpoint through <c>ILocalEmbeddings</c>.
    /// </summary>
    public static IServiceCollection AddKnowledgeModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.Configure<KnowledgeOptions>(configuration.GetSection(KnowledgeOptions.Section));
        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<KnowledgeDbContext>(options => KnowledgePersistence.Configure(options, connectionString));
        services.TryAddScoped<IEmbeddingGenerator<string, Embedding<float>>, GatewayEmbeddingGenerator>();
        services.AddScoped<PassageEmbedder>();
        services.AddScoped<PassageIndexer>();
        services.AddScoped<ScopeResolver>();
        services.AddScoped<KnowledgeSearch>();
        services.AddScoped<IKnowledgeSearch, ScopedKnowledgeSearch>();
        services.TryAddSingleton<IDocumentTextExtractor, PdfTextExtractor>();
        services.TryAddSingleton<IPassageChunker, PassageChunker>();
        services.AddScoped<KnowledgeIndexWorker>();
        services.AddHostedService<KnowledgeIndexHostedService>();
        services.AddScoped<IQueryHandler<SearchKnowledge.Query, SearchResult?>, SearchKnowledge.Handler>();
        services.AddScoped<IValidator<SearchKnowledge.Query>, SearchKnowledge.Validator>();
        return services;
    }

    /// <summary>Maps the search endpoints (web and agent route group).</summary>
    public static IEndpointRouteBuilder MapKnowledgeEndpoints(this IEndpointRouteBuilder routes)
    {
        SearchKnowledge.MapEndpoint(routes);
        return routes;
    }

    /// <summary>Applies the module migrations. Run after the core, Languages and Platform migrations.</summary>
    public static async Task MigrateKnowledgeAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KnowledgeDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
