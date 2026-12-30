using DomusMind.Modules.Platform.Contracts;
using System.Data.Common;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Documents.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Documents;

public static class DocumentsModule
{
    /// <summary>
    /// Registers the Documents context on the connection the host supplies. The host passes the core connection, so a
    /// document write and its event log entry share one connection and one transaction.
    /// </summary>
    public static IServiceCollection AddDocumentsPersistence(this IServiceCollection services,
        Func<IServiceProvider, DbConnection> connection)
    {
        services.AddDbContext<DocumentsDbContext>((provider, options) =>
            options.UseNpgsql(connection(provider), npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", DocumentsDbContext.Schema)));
        services.AddScoped<IEventLogCommitParticipant, DocumentsEventCommitParticipant>();
        return services;
    }

    public static async Task MigrateDocumentsAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DocumentsDbContext>().Database.MigrateAsync(cancellationToken);
    }

    public static IServiceCollection AddDocumentsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DocumentPilotOptions>().Bind(configuration.GetSection("Documents"));
        services.AddSingleton<FamilyFilesLocation>();
        services.AddSingleton<IDocumentStorage, PrivateDocumentVolume>();
        services.AddSingleton<IDocumentTextExtractor, PdfDocumentTextExtractor>();
        services.AddSingleton<IDocumentSynopsisInput, PdfSynopsisInput>();
        services.AddSingleton<DocumentRemovalState>();
        services.AddScoped<DocumentRemovalReconciler>();
        services.AddScoped<DocumentRestrictions>();
        services.AddHostedService<DocumentRemovalGuard>();
        if (!string.IsNullOrEmpty(configuration["Documents:FamilyFilesRoot"]))
            services.AddHostedService<FamilyFilesWorker>();
        services.AddScoped<DocumentAccess>();
        services.AddScoped<DocumentKnowledgeSource>();
        services.AddScoped<IAgentDocumentAccess>(provider => provider.GetRequiredService<DocumentKnowledgeSource>());
        services.AddScoped<IDocumentCitationSource>(provider => provider.GetRequiredService<DocumentKnowledgeSource>());
        services.AddScoped<IPermittedVersionSource>(provider => provider.GetRequiredService<DocumentKnowledgeSource>());
        services.AddScoped<IDocumentContentSource>(provider => provider.GetRequiredService<DocumentKnowledgeSource>());
        services.AddScoped<ISourceVersions>(provider => provider.GetRequiredService<DocumentKnowledgeSource>());
        services.AddScoped<IIndexableVersionSource>(provider => provider.GetRequiredService<DocumentKnowledgeSource>());
        services.AddScoped<IDocumentImportReceiptReader>(provider => provider.GetRequiredService<DocumentAccess>());
        services.AddScoped<IDocumentTelegramIndexReader>(provider => provider.GetRequiredService<DocumentAccess>());
        services.AddScoped<IDocumentIndexWriteLock, DocumentIndexWriteLock>();
        services.AddScoped<DocumentWrites>();
        services.AddScoped<IngestDocumentPdf>();
        services.AddScoped<ManageDocumentContentIndex>();
        if (configuration.GetValue<bool>("Documents:NativeSearchEnabled"))
        {
            services.AddScoped<NativeDocumentRetrieval>();
            services.AddScoped<IDocumentTelegramIndexReader, NativeTelegramDocumentIndexReader>();
        }
        if (configuration.GetValue<bool>("Documents:NativeAssistanceEnabled"))
        {
            services.AddScoped<LocalDocumentAssistance>();
            services.AddScoped<IDocumentSynopsisGenerator>(provider => provider.GetRequiredService<LocalDocumentAssistance>());
            services.AddScoped<IDocumentAnswerComposer>(provider => provider.GetRequiredService<LocalDocumentAssistance>());
        }
        services.AddScoped<DocumentContentSearch>();
        services.AddScoped<IDocumentGroupSearch>(provider => provider.GetRequiredService<DocumentContentSearch>());
        services.AddScoped<DocumentTelegramImports>();
        services.AddScoped<IDocumentTelegramImports>(provider => provider.GetRequiredService<DocumentTelegramImports>());
        services.AddScoped<IDocumentTelegramIndexing>(provider => provider.GetRequiredService<DocumentTelegramImports>());
        services.AddScoped<DocumentIndexObserver>();
        services.AddScoped<DocumentSynopsisWork>();
        services.AddScoped<DocumentKnowledgeWork>();
        services.AddScoped<IDocumentFamilyIndexEnroller>(provider => provider.GetRequiredService<DocumentKnowledgeWork>());
        services.AddScoped<IQueryHandler<GetTelegramDocumentImports.Query, TelegramDocumentImportsModel>, GetTelegramDocumentImports.Handler>();
        services.AddScoped<IQueryHandler<GetDocumentSynopsis.Query, DocumentSynopsisModel>, GetDocumentSynopsis.Handler>();
        services.AddScoped<ICommandHandler<UpdateDocumentSynopsis.Command, DocumentSynopsisModel>, UpdateDocumentSynopsis.Handler>();
        services.AddScoped<IQueryHandler<AskDocumentQuestion.Query, DocumentQuestionModel>, AskDocumentQuestion.Handler>();
        services.AddScoped<ICommandHandler<DeleteDocument.Command, DocumentDeletionModel>, DeleteDocument.Handler>();
        services.AddScoped<IQueryHandler<GetDocumentsPilotStatus.Query, DocumentStatusModel>, GetDocumentsPilotStatus.Handler>();
        services.AddScoped<ICommandHandler<SetFamilyFilesFolder, bool>, SetFamilyFilesFolderHandler>();
        services.AddScoped<IQueryHandler<ListDocuments.Query, DocumentListModel>, ListDocuments.Handler>();
        services.AddScoped<IQueryHandler<GetDocument.Query, DocumentModel>, GetDocument.Handler>();
        services.AddScoped<IQueryHandler<DownloadDocument.Query, DownloadDocument.Result>, DownloadDocument.Handler>();
        services.AddScoped<ICommandHandler<RegisterDocumentPdf.Command, DocumentModel>, RegisterDocumentPdf.Handler>();
        services.AddScoped<ICommandHandler<RegisterDocumentReference.Command, DocumentModel>, RegisterDocumentReference.Handler>();
        services.AddScoped<ICommandHandler<ReplaceDocumentPdf.Command, DocumentModel>, ReplaceDocumentPdf.Handler>();
        services.AddScoped<ICommandHandler<SetDocumentReaders.Command, DocumentModel>, SetDocumentReaders.Handler>();
        services.AddScoped<ICommandHandler<SetDocumentAsset.Command, DocumentModel>, SetDocumentAsset.Handler>();
        services.AddScoped<ICommandHandler<RevokeDocumentTelegramSearch.Command, DocumentModel>, RevokeDocumentTelegramSearch.Handler>();
        services.AddScoped<IQueryHandler<GetDocumentContentIndex.Query, DocumentContentIndexModel>, GetDocumentContentIndex.Handler>();
        services.AddScoped<ICommandHandler<SetDocumentContentIndex.Command, DocumentContentIndexModel>, SetDocumentContentIndex.Handler>();
        services.AddScoped<ICommandHandler<RefreshDocumentContentIndex.Command, DocumentContentIndexModel>, RefreshDocumentContentIndex.Handler>();
        services.AddScoped<IQueryHandler<SearchDocumentContent.Request, DocumentContentSearchModel>, SearchDocumentContent.Handler>();
        services.AddHostedService<DocumentSynopsisWorker>();
        services.AddHostedService<DocumentIndexObservationWorker>();
        return services;
    }

    public static Task<bool> ChangeFamilyFilesFolderAsync(ICommandDispatcher commands, Guid familyId, Guid userId,
        SetFamilyFilesFolderRequest request, CancellationToken ct) =>
        commands.Dispatch(new SetFamilyFilesFolder(familyId, userId, request.ExpectedFolder, request.Folder), ct);

    public static IEndpointRouteBuilder MapDocumentsEndpoints(this IEndpointRouteBuilder routes)
    {
        GetDocumentsPilotStatus.MapEndpoint(routes);
        GetTelegramDocumentImports.MapEndpoint(routes);
        AskDocumentQuestion.MapEndpoint(routes);
        SearchDocumentContent.MapEndpoint(routes);
        ListDocuments.MapEndpoint(routes);
        RegisterDocumentPdf.MapEndpoint(routes);
        RegisterDocumentReference.MapEndpoint(routes);
        GetDocument.MapEndpoint(routes);
        DownloadDocument.MapEndpoint(routes);
        ReplaceDocumentPdf.MapEndpoint(routes);
        SetDocumentReaders.MapEndpoint(routes);
        SetDocumentAsset.MapEndpoint(routes);
        RevokeDocumentTelegramSearch.MapEndpoint(routes);
        DeleteDocument.MapEndpoint(routes);
        GetDocumentContentIndex.MapEndpoint(routes);
        SetDocumentContentIndex.MapEndpoint(routes);
        RefreshDocumentContentIndex.MapEndpoint(routes);
        GetDocumentSynopsis.MapEndpoint(routes);
        UpdateDocumentSynopsis.MapEndpoint(routes);
        return routes;
    }
}
