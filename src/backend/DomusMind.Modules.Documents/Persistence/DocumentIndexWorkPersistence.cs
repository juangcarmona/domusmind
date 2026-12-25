using DomusMind.Application.Features.Documents;
using DomusMind.Domain.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Documents.Persistence;

internal sealed class DocumentIndexWorkPersistence : IEntityTypeConfiguration<DocumentIndexWork>
{
    public void Configure(EntityTypeBuilder<DocumentIndexWork> builder)
    {
        builder.ToTable("household_document_index_work");
        builder.HasKey(x => x.DocumentId);
        builder.Property(x => x.DocumentId).HasColumnName("document_id")
            .HasConversion(id => id.Value, id => new DocumentId(id)).ValueGeneratedNever();
        builder.Property(x => x.FamilyId).HasColumnName("family_id");
        builder.Property(x => x.FileId).HasColumnName("file_id");
        builder.Property(x => x.NextAttemptAtUtc).HasColumnName("next_attempt_at_utc");
        builder.Property(x => x.State).HasColumnName("state").HasMaxLength(24);
        builder.Property(x => x.ErrorCode).HasColumnName("error_code").HasMaxLength(80);
        builder.HasIndex(x => x.NextAttemptAtUtc);
        builder.HasOne<HouseholdDocument>().WithOne().HasForeignKey<DocumentIndexWork>(x => x.DocumentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
