using DomusMind.Agents.Contracts;
using DomusMind.Modules.Knowledge.RememberedFacts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Endpoints;
using DomusMind.Modules.Knowledge.Extraction;
using DomusMind.Modules.Knowledge.Indexing;
using DomusMind.Modules.Knowledge.Handoffs;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Memory;
using DomusMind.Modules.Knowledge.Removal;
using DomusMind.Modules.Knowledge.Search;
using DomusMind.Modules.ModelGateway.Contracts;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Contracts;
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
        services.AddOptions<KnowledgeOptions>().Bind(configuration.GetSection(KnowledgeOptions.Section))
            .PostConfigure(options => options.EmbeddingModel = configuration["Models:EmbeddingModel"] ?? ILocalEmbeddings.DefaultModel)
            .Validate(options => options.EmbeddingDimensions is > 0 and <= 16000,
                "Knowledge embedding dimensions must be between 1 and 16000.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.EmbeddingModel) && options.EmbeddingModel.Length <= 200
                && options.EmbeddingRevision is { Length: <= 200 }, "The embedding model and revision must be bounded identifiers.")
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<KnowledgeDbContext>(options => KnowledgePersistence.Configure(options, connectionString));
        services.TryAddScoped<IEmbeddingGenerator<string, Embedding<float>>, GatewayEmbeddingGenerator>();
        services.AddScoped<PassageEmbedder>();
        services.AddScoped<PassageIndexer>();
        services.AddScoped<ScopeResolver>();
        services.AddScoped<KnowledgeSearch>();
        services.AddScoped<IKnowledgeSearch, ScopedKnowledgeSearch>();
        services.AddScoped<IKnowledgeDocumentSearch, AuthorizedDocumentSearch>();
        services.TryAddSingleton<IDocumentTextExtractor, PdfTextExtractor>();
        services.TryAddSingleton<IPassageChunker, PassageChunker>();
        if (configuration.GetValue<bool>("Knowledge:NativeIndexingEnabled"))
        {
            services.TryAddScoped<IIndexJobQueue, PlatformIndexJobQueue>();
            services.AddScoped<KnowledgeIndexDiscovery>();
            services.AddScoped<KnowledgeIndexWorker>();
        }
        services.AddHostedService<KnowledgeIndexHostedService>();
        AddRemovalGuard(services);
        services.AddScoped<IQueryHandler<SearchKnowledge.Query, SearchResult?>, SearchKnowledge.Handler>();
        services.AddScoped<IValidator<SearchKnowledge.Query>, SearchKnowledge.Validator>();
        AddMemory(services);
        services.AddScoped<HomeReferenceFacts>();
        services.AddScoped<IRememberedHomeReadTarget>(sp => sp.GetRequiredService<HomeReferenceFacts>());
        services.AddSingleton<IPrivateRequestContextFilter, HomeReferenceStatements>();
        services.AddScoped<IQueryHandler<RecallHomeReference.Query, HomeReferenceToolResponse>, RecallHomeReference.Handler>();
        services.AddScoped<ICommandHandler<RememberHomeReference.Command, HomeReferenceToolResponse>, RememberHomeReference.Handler>();
        services.AddScoped<IQueryHandler<ListHomeReferences.Query, IReadOnlyList<RememberedHomeReferenceView>?>, ListHomeReferences.Handler>();
        services.AddScoped<ICommandHandler<ForgetHomeReference.Command, bool>, ForgetHomeReference.Handler>();
        services.AddScoped<RememberedFactReader>();
        services.AddScoped<IRememberedFactEvidence>(sp => sp.GetRequiredService<RememberedFactReader>());
        services.AddScoped<IQueryHandler<RecallRememberedFacts.Query, FactLookup?>, RecallRememberedFacts.Handler>();
        return services;
    }

    /// <summary>Reconciliation with the core removal ledger (ADR-0027). The hosted service is registered first so it runs before the index worker.</summary>
    private static void AddRemovalGuard(IServiceCollection services)
    {
        services.TryAddSingleton<ReconciliationStatus>();
        services.AddScoped<RemovalReconciler>();
        services.AddScoped<IKnowledgeReadGate, KnowledgeReadGate>();
        services.AddScoped<KnowledgeRebuild>();
        services.AddHostedService<RemovalGuard>();
    }

    private static void AddMemory(IServiceCollection services)
    {
        services.TryAddSingleton<IMemoryAcceptanceAuthority, AnyMemberAuthority>();
        services.AddScoped<SourceRecheck>();
        services.AddScoped<MemoryEntries>();
        services.AddScoped<MemoryReader>();
        services.AddScoped<HandoffSender>();
        services.AddScoped<HandoffReceiver>();
        services.AddScoped<MemoryActorResolver>();
        services.AddScoped<ICommandHandler<RecordMemory.Command, Outcome<MemoryView>>, RecordMemory.Handler>();
        services.AddScoped<ICommandHandler<EditMemory.Command, Outcome<MemoryView>>, EditMemory.Handler>();
        services.AddScoped<ICommandHandler<AcceptMemory.Command, Outcome<MemoryView>>, AcceptMemory.Handler>();
        services.AddScoped<ICommandHandler<WithdrawMemory.Command, Outcome<bool>>, WithdrawMemory.Handler>();
        services.AddScoped<IQueryHandler<ListMemory.Query, Outcome<IReadOnlyList<MemoryView>>>, ListMemory.Handler>();
        services.AddScoped<IQueryHandler<ReadMemory.Query, Outcome<MemoryView>>, ReadMemory.Handler>();
        services.AddScoped<ICommandHandler<SealHandoff.Command, Outcome<HandoffSealed>>, SealHandoff.Handler>();
        services.AddScoped<ICommandHandler<CorrectHandoff.Command, Outcome<HandoffSealed>>, CorrectHandoff.Handler>();
        services.AddScoped<IQueryHandler<OpenHandoff.Query, Outcome<HandoffOpening>>, OpenHandoff.Handler>();
        services.AddScoped<ICommandHandler<AcknowledgeHandoff.Command, Outcome<bool>>, AcknowledgeHandoff.Handler>();
    }

    /// <summary>Maps the search, memory and handoff endpoints (web and agent route group).</summary>
    public static IEndpointRouteBuilder MapKnowledgeEndpoints(this IEndpointRouteBuilder routes)
    {
        SearchKnowledge.MapEndpoint(routes);
        RecallHomeReference.MapEndpoint(routes);
        RememberHomeReference.MapEndpoint(routes);
        ListHomeReferences.MapEndpoint(routes);
        ForgetHomeReference.MapEndpoint(routes);
        RecallRememberedFacts.MapEndpoint(routes);
        RecordMemory.MapEndpoint(routes);
        ListMemory.MapEndpoint(routes);
        ReadMemory.MapEndpoint(routes);
        EditMemory.MapEndpoint(routes);
        AcceptMemory.MapEndpoint(routes);
        WithdrawMemory.MapEndpoint(routes);
        SealHandoff.MapEndpoint(routes);
        CorrectHandoff.MapEndpoint(routes);
        OpenHandoff.MapEndpoint(routes);
        AcknowledgeHandoff.MapEndpoint(routes);
        return routes;
    }

    /// <summary>
    /// The rebuild command: deletes every passage, applies the whole removal ledger again and leaves the owning modules to queue their
    /// current versions for indexing. Returns false when the ledger could not be read (reads then stay closed).
    /// </summary>
    public static async Task<bool> RebuildIndexAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<KnowledgeRebuild>().RebuildAsync(cancellationToken);
    }

    /// <summary>Applies the module migrations. Run after the core, Languages and Platform migrations.</summary>
    public static async Task MigrateKnowledgeAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KnowledgeDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
