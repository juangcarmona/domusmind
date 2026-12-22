using DomusMind.Application.Features.Documents;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Documents;

public static class DocumentsInfrastructureRegistration
{
    public static void AddDocumentsInfrastructure(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DocumentPilotOptions>().Bind(configuration.GetSection("Documents"));
        services.AddSingleton<IDocumentStorage, PrivateDocumentVolume>();
        services.AddScoped<IDocumentWriteLock, DocumentWriteLock>();
        services.AddScoped<IDocumentIndexWriteLock, DocumentIndexWriteLock>();
        services.AddSingleton<IDocumentTextExtractor, PdfDocumentTextExtractor>();
        services.AddScoped<DocumentIndexObserver>();
        services.AddScoped<ManageDocumentContentIndex>();
        services.AddScoped<DocumentKnowledgeWork>();
        services.AddSingleton<IDocumentSynopsisInput, PdfSynopsisInput>();
        services.AddScoped<DocumentSynopsisWork>();
        services.AddHostedService<DocumentSynopsisWorker>();
        services.AddHostedService<DocumentIndexObservationWorker>();
    }
}
