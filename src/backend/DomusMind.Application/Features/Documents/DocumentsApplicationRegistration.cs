using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Documents;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Application.Features.Documents;

public static class DocumentsApplicationRegistration
{
    public static void AddDocumentsApplication(IServiceCollection services)
    {
        services.AddScoped<DocumentAccess>();
        services.AddScoped<IDocumentImportReceiptReader>(provider => provider.GetRequiredService<DocumentAccess>());
        services.AddScoped<IDocumentTelegramIndexReader>(provider => provider.GetRequiredService<DocumentAccess>());
        services.AddScoped<IDocumentFamilyTimeZoneReader, DomusMind.Application.Features.Family.DocumentFamilyTimeZoneReader>();
        services.AddScoped<IDocumentAssetAvailability, DomusMind.Application.Features.HouseholdAssets.DocumentAssetAvailability>();
        services.AddScoped<IDocumentFamilyMembers, DomusMind.Application.Features.Family.DocumentFamilyMembers>();
        services.AddScoped<ICommandHandler<RefreshDocumentContentIndexCommand, DocumentContentIndexModel>, ManageDocumentContentIndex>();

        services.AddScoped<IngestDocumentPdf>();
        services.AddScoped<SaveTelegramDocumentImport>();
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
    }
}
