using DomusMind.Application.Features.Documents;
using DomusMind.Domain.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Documents.Persistence;

internal sealed class DocumentSynopsisPersistence : IEntityTypeConfiguration<DocumentSynopsis>
{
    public void Configure(EntityTypeBuilder<DocumentSynopsis> builder)
    {
        builder.ToTable("household_document_synopses");
        builder.HasKey(s => s.FileId);
        builder.Property(s => s.FileId).ValueGeneratedNever();
        builder.Property(s => s.DocumentId).HasConversion(id => id.Value, id => new DocumentId(id));
        builder.Property(s => s.State).HasMaxLength(24);
        builder.Property(s => s.Source).HasMaxLength(16);
        builder.Property(s => s.Text).HasMaxLength(240);
        builder.Property(s => s.Profile).HasMaxLength(100);
        builder.Property(s => s.Version).IsConcurrencyToken();
        builder.HasIndex(s => new { s.State, s.NextAttemptAtUtc });
        builder.HasOne<HouseholdDocument>().WithMany().HasForeignKey(s => s.DocumentId).OnDelete(DeleteBehavior.Restrict);
    }
}
