using DomusMind.Application.Features.Documents;
using DomusMind.Domain.Documents;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents.Persistence;

internal sealed class DocumentsDbContext(DbContextOptions<DocumentsDbContext> options) : DbContext(options)
{
    internal const string Schema = "documents";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfiguration(new DocumentPersistence());
        modelBuilder.ApplyConfiguration(new DocumentIndexPersistence());
        modelBuilder.ApplyConfiguration(new DocumentIndexWorkPersistence());
        modelBuilder.ApplyConfiguration(new DocumentSynopsisPersistence());
    }
}
