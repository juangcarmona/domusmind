using DomusMind.Application.Features.Documents;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Documents;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Documents;

public static class DocumentsModule
{
    public static IServiceCollection AddDocumentsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DocumentPilotOptions>().Bind(configuration.GetSection("Documents"));
        services.AddSingleton<IDocumentStorage, PrivateDocumentVolume>();
        services.AddSingleton<IDocumentTextExtractor, PdfDocumentTextExtractor>();
        services.AddSingleton<IDocumentSynopsisInput, PdfSynopsisInput>();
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
        services.AddScoped<IQueryHandler<ListDocuments.Query, DocumentListModel>, ListDocuments.Handler>();
        services.AddScoped<IQueryHandler<GetDocument.Query, DocumentModel>, GetDocument.Handler>();
        services.AddScoped<IQueryHandler<DownloadDocument.Query, DownloadDocument.Result>, DownloadDocument.Handler>();
        services.AddHostedService<DocumentSynopsisWorker>();
        services.AddHostedService<DocumentIndexObservationWorker>();
        return services;
    }

    public static void MapDocumentsEndpoints(this IEndpointRouteBuilder routes)
    {
        GetTelegramDocumentImports.MapEndpoint(routes);
        GetDocumentSynopsis.MapEndpoint(routes);
        UpdateDocumentSynopsis.MapEndpoint(routes);
        AskDocumentQuestion.MapEndpoint(routes);
        DeleteDocument.MapEndpoint(routes);
        GetDocumentsPilotStatus.MapEndpoint(routes);
        ListDocuments.MapEndpoint(routes);
        GetDocument.MapEndpoint(routes);
        DownloadDocument.MapEndpoint(routes);
    }
}
