using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Platform.Persistence;

internal sealed class WorkItemConfiguration : IEntityTypeConfiguration<WorkItem>
{
    public void Configure(EntityTypeBuilder<WorkItem> builder)
    {
        builder.ToTable("work_items", t =>
        {
            t.HasCheckConstraint("ck_work_items_status", "status IN ('queued','claimed','completed','failed','expired','cancelled')");
            t.HasCheckConstraint("ck_work_items_routing", "routing IN ('local_only','hosted_allowed')");
            t.HasCheckConstraint("ck_work_items_depth", "depth BETWEEN 0 AND 1");
            t.HasCheckConstraint("ck_work_items_attempts", "attempts >= 0 AND max_attempts >= 1");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id")
            .HasConversion(id => id.Value, value => new WorkItemId(value)).ValueGeneratedNever();
        builder.Property(x => x.Kind).HasColumnName("kind").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Agent).HasColumnName("agent").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
        builder.Property(x => x.OutcomeCode).HasColumnName("outcome_code").HasMaxLength(64);
        builder.Property(x => x.Outcome).HasColumnName("outcome").HasColumnType("jsonb");
        builder.Property(x => x.Attempts).HasColumnName("attempts");
        builder.Property(x => x.MaxAttempts).HasColumnName("max_attempts");
        builder.Property(x => x.DeadlineAt).HasColumnName("deadline_at");
        builder.Property(x => x.LeaseGeneration).HasColumnName("lease_generation");
        builder.Property(x => x.LeaseExpiresAt).HasColumnName("lease_expires_at");
        builder.Property(x => x.ClaimedBy).HasColumnName("claimed_by").HasMaxLength(128);
        builder.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(200).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        builder.Property(x => x.CompletedAt).HasColumnName("completed_at");
        builder.Property(x => x.ParentId).HasColumnName("parent_id");
        builder.Property(x => x.RootId).HasColumnName("root_id");
        builder.Property(x => x.Depth).HasColumnName("depth");
        builder.Property(x => x.Requester).HasColumnName("requester");
        builder.Property(x => x.Routing).HasColumnName("routing").HasMaxLength(16).IsRequired();
        builder.Property(x => x.DocumentDerived).HasColumnName("document_derived");
        builder.Property(x => x.ListEvidence).HasColumnName("list_evidence").HasDefaultValueSql("ARRAY[]::uuid[]");
        builder.Property(x => x.DocumentEvidence).HasColumnName("document_evidence").HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb");
        builder.Property(x => x.CancelledAt).HasColumnName("cancelled_at");
        builder.HasIndex(x => x.RootId).HasDatabaseName("ix_work_items_root_id");
        builder.HasIndex(x => x.ParentId).HasDatabaseName("ix_work_items_parent_id");
        builder.HasIndex(x => x.IdempotencyKey).IsUnique().HasDatabaseName("ux_work_items_idempotency_key");
        builder.HasIndex(x => new { x.Status, x.LeaseExpiresAt }).HasDatabaseName("ix_work_items_status_lease_expires_at");
        builder.HasIndex(x => new { x.Status, x.CreatedAt }).HasDatabaseName("ix_work_items_status_created_at");
    }
}
