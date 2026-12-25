using DomusMind.Application.Features.Documents;
using DomusMind.Domain.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Documents.Persistence;

internal sealed class DocumentIndexPersistence : IEntityTypeConfiguration<DocumentContentIndex>
{
    public void Configure(EntityTypeBuilder<DocumentContentIndex> builder)
    {
        builder.ToTable("household_document_content_index");
        builder.HasKey(x => x.DocumentId);
        builder.Property(x => x.DocumentId).HasColumnName("document_id")
            .HasConversion(id => id.Value, id => new DocumentId(id)).ValueGeneratedNever();
        builder.Property(x => x.FamilyId).HasColumnName("family_id");
        builder.Property(x => x.FileId).HasColumnName("file_id");
        builder.Property(x => x.FileRevision).HasColumnName("file_revision");
        builder.Property(x => x.Profile).HasColumnName("profile").HasMaxLength(80);
        builder.Property(x => x.TextDigest).HasColumnName("text_digest").HasMaxLength(64);
        builder.Property(x => x.SourceRevision).HasColumnName("source_revision").HasMaxLength(128);
        builder.Property(x => x.ActiveSourceRevision).HasColumnName("active_source_revision").HasMaxLength(128);
        builder.Property(x => x.OperationId).HasColumnName("operation_id");
        builder.Property(x => x.LastObservedAtUtc).HasColumnName("last_observed_at_utc");
        builder.Property(x => x.RequiresTelegramSearchConsent).HasColumnName("requires_telegram_search_consent");
        builder.Property(x => x.State).HasColumnName("state").HasMaxLength(24);
        builder.Property(x => x.LinePages).HasColumnName("line_pages");
        builder.HasIndex(x => new { x.FamilyId, x.State });
        builder.HasOne<HouseholdDocument>().WithOne().HasForeignKey<DocumentContentIndex>(x => x.DocumentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
