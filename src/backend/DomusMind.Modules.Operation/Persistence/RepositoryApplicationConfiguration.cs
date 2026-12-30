using DomusMind.Domain.Operation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Operation.Persistence;

internal sealed class RepositoryApplicationConfiguration : IEntityTypeConfiguration<RepositoryApplication>
{
    public void Configure(EntityTypeBuilder<RepositoryApplication> b)
    {
        b.ToTable("repository_applications", OperationDbContext.Schema); b.HasKey(p => p.Id);
        b.Property(p => p.Id).HasColumnName("id");
        b.Property(p => p.RootWorkId).HasColumnName("root_work_id");
        b.Property(p => p.OwnerAccountId).HasColumnName("owner_account_id");
        b.Property(p => p.NodeId).HasColumnName("node_id");
        b.Property(p => p.ProfileRevision).HasColumnName("profile_revision");
        b.Property(p => p.PreparationId).HasColumnName("preparation_id");
        b.Property(p => p.ArtifactSha256).HasColumnName("artifact_sha256").HasMaxLength(64).IsRequired();
        b.Property(p => p.SpecificationDigest).HasColumnName("specification_digest").HasMaxLength(64).IsRequired();
        b.Property(p => p.PreviewJson).HasColumnName("preview").HasMaxLength(65536).IsRequired();
        b.Property(p => p.CreatedAt).HasColumnName("created_at");
        b.Property(p => p.ExpiresAt).HasColumnName("expires_at");
        b.Property(p => p.ConfirmedAt).HasColumnName("confirmed_at");
        b.Property(p => p.WorkNotAfter).HasColumnName("work_not_after");
        b.Property(p => p.ReceiptExecutionId).HasColumnName("receipt_execution_id");
        b.Property(p => p.ReceiptSha256).HasColumnName("receipt_sha256").HasMaxLength(64);
        b.Property(p => p.ReceiptJson).HasColumnName("receipt").HasMaxLength(16384);
        b.Property(p => p.Revision).HasColumnName("revision").IsConcurrencyToken();
        b.Ignore(p => p.DomainEvents); b.Ignore(p => p.AggregateId);
        b.HasIndex(p => p.RootWorkId).IsUnique(); b.HasIndex(p => new { p.OwnerAccountId, p.CreatedAt });
        b.HasOne<Domain.OperationNode>().WithMany().HasForeignKey(p => p.NodeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<RepositoryPreparation>().WithMany().HasForeignKey(p => p.PreparationId).OnDelete(DeleteBehavior.Restrict);
    }
}
