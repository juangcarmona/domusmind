using DomusMind.Modules.Documents.Contracts;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Documents;

public static class DocumentsInfrastructureRegistration
{
    public static void AddDocumentsInfrastructure(IServiceCollection services, IConfiguration configuration)
    {
        services.AddDocumentsPersistence(provider =>
            provider.GetRequiredService<DomusMindDbContext>().Database.GetDbConnection());
        services.AddScoped<IDocumentWriteLock, DocumentWriteLock>();
    }
}
