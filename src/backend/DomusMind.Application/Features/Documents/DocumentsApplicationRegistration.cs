using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Documents;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Application.Features.Documents;

public static class DocumentsApplicationRegistration
{
    public static void AddDocumentsApplication(IServiceCollection services)
    {
        services.AddScoped<DocumentAccess>();
        services.AddScoped<IQueryHandler<GetDocumentSynopsisQuery, DocumentSynopsisModel>, ManageDocumentSynopsis>();
        services.AddScoped<ICommandHandler<UpdateDocumentSynopsisCommand, DocumentSynopsisModel>, ManageDocumentSynopsis>();
        services.AddScoped<ICommandHandler<DeleteDocumentCommand, DocumentDeletionModel>, DeleteDocument>();
        services.AddScoped<IQueryHandler<AskDocumentQuestionQuery, DocumentQuestionModel>, AskDocumentQuestion>();
        services.AddScoped<ICommandHandler<RefreshDocumentContentIndexCommand, DocumentContentIndexModel>, ManageDocumentContentIndex>();

        services.AddScoped<IngestDocumentPdf>();
        services.AddScoped<SaveTelegramDocumentImport>();
        services.AddScoped<IQueryHandler<GetTelegramDocumentImportsQuery, TelegramDocumentImportsModel>, GetTelegramDocumentImports>();
        services.AddScoped<ICommandHandler<SetDocumentContentIndexCommand, DocumentContentIndexModel>, ManageDocumentContentIndex>();
        services.AddScoped<IQueryHandler<GetDocumentContentIndexQuery, DocumentContentIndexModel>, ManageDocumentContentIndex>();
        services.AddScoped<IQueryHandler<SearchDocumentContentQuery, DocumentContentSearchModel>, SearchDocumentContent>();
        services.AddScoped(provider => (SearchDocumentContent)provider
            .GetRequiredService<IQueryHandler<SearchDocumentContentQuery, DocumentContentSearchModel>>());
        services.AddScoped<ICommandHandler<RegisterPdfCommand, DocumentModel>, WriteDocument>();
        services.AddScoped<ICommandHandler<RegisterDocumentReferenceCommand, DocumentModel>, WriteDocument>();
        services.AddScoped<ICommandHandler<ReplaceDocumentPdfCommand, DocumentModel>, WriteDocument>();
        services.AddScoped<ICommandHandler<SetDocumentAssetCommand, DocumentModel>, WriteDocument>();
        services.AddScoped<ICommandHandler<SetDocumentReadersCommand, DocumentModel>, WriteDocument>();
        services.AddScoped<ICommandHandler<RevokeDocumentTelegramSearchCommand, DocumentModel>, WriteDocument>();
        services.AddScoped<IQueryHandler<GetDocumentsPilotStatusQuery, DocumentStatusModel>, ReadDocument>();
        services.AddScoped<IQueryHandler<ListDocumentsQuery, DocumentListModel>, ReadDocument>();
        services.AddScoped<IQueryHandler<GetDocumentQuery, DocumentModel>, ReadDocument>();
        services.AddScoped<IQueryHandler<DownloadDocumentQuery, DocumentDownload>, ReadDocument>();
    }
}
