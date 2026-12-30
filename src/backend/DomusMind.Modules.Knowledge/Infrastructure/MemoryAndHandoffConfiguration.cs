using DomusMind.Modules.Knowledge.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Knowledge.Infrastructure;

internal sealed class MemoryEntryConfiguration : IEntityTypeConfiguration<MemoryEntry>
{
    public void Configure(EntityTypeBuilder<MemoryEntry> builder)
    {
        builder.ToTable("memory_entries", t =>
            {
                t.HasCheckConstraint("ck_memory_entries_state", "state IN ('proposal','accepted','check_again')");
                t.HasCheckConstraint("ck_memory_entries_household", "legacy_unscoped = (household_id IS NULL)");
            });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id")
            .HasConversion(id => id.Value, value => new MemoryEntryId(value)).ValueGeneratedNever();
        builder.Property(x => x.HouseholdId).HasColumnName("household_id");
        builder.Property(x => x.LegacyUnscoped).HasColumnName("legacy_unscoped");
        builder.HasIndex(x => x.HouseholdId).HasDatabaseName("ix_memory_entries_household").HasFilter("household_id IS NOT NULL");
        builder.Property(x => x.Type).HasColumnName("type").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Owner).HasColumnName("owner").HasMaxLength(128).IsRequired();
        builder.Property(x => x.Audience).HasColumnName("audience").HasMaxLength(128).IsRequired();
        builder.Property(x => x.SourceModule).HasColumnName("source_module").HasMaxLength(64);
        builder.Property(x => x.SourceRecordId).HasColumnName("source_record_id").HasMaxLength(128);
        builder.Property(x => x.SourceVersion).HasColumnName("source_version").HasMaxLength(64);
        builder.Property(x => x.State).HasColumnName("state").HasMaxLength(16).IsRequired();
        builder.Property(x => x.Version).HasColumnName("version");
        builder.Property(x => x.AcceptedVersion).HasColumnName("accepted_version");
        builder.Property(x => x.AcceptedBy).HasColumnName("accepted_by").HasMaxLength(128);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.Property(x => x.ExpiresAt).HasColumnName("expires_at");
        builder.Property(x => x.Body).HasColumnName("body").IsRequired();
        builder.HasIndex(x => new { x.SourceModule, x.SourceRecordId }).HasDatabaseName("ix_memory_entries_source");
        builder.HasIndex(x => x.ExpiresAt).HasDatabaseName("ix_memory_entries_expires_at");
    }
}

internal sealed class HandoffConfiguration : IEntityTypeConfiguration<Handoff>
{
    public void Configure(EntityTypeBuilder<Handoff> builder)
    {
        builder.ToTable("handoffs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id")
            .HasConversion(id => id.Value, value => new HandoffId(value)).ValueGeneratedNever();
        builder.Property(x => x.Version).HasColumnName("version");
        builder.Property(x => x.HouseholdId).HasColumnName("household_id");
        builder.Property(x => x.Sender).HasColumnName("sender").HasMaxLength(128).IsRequired();
        builder.Property(x => x.Recipient).HasColumnName("recipient").HasMaxLength(128).IsRequired();
        builder.Property(x => x.Objective).HasColumnName("objective").HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
        builder.Property(x => x.SealedAt).HasColumnName("sealed_at");
        builder.HasMany(x => x.Entries).WithOne().HasForeignKey(x => x.HandoffId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => x.Recipient).HasDatabaseName("ix_handoffs_recipient");
    }
}

internal sealed class HandoffEntryConfiguration : IEntityTypeConfiguration<HandoffEntry>
{
    public void Configure(EntityTypeBuilder<HandoffEntry> builder)
    {
        builder.ToTable("handoff_entries");
        builder.HasKey(x => new { x.HandoffId, x.EntryId });
        builder.Property(x => x.HandoffId).HasColumnName("handoff_id")
            .HasConversion(id => id.Value, value => new HandoffId(value));
        builder.Property(x => x.EntryId).HasColumnName("entry_id")
            .HasConversion(id => id.Value, value => new MemoryEntryId(value));
        builder.Property(x => x.Ordinal).HasColumnName("ordinal");
    }
}

internal sealed class HandoffReceiptConfiguration : IEntityTypeConfiguration<HandoffReceipt>
{
    public void Configure(EntityTypeBuilder<HandoffReceipt> builder)
    {
        builder.ToTable("handoff_receipts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.HandoffId).HasColumnName("handoff_id")
            .HasConversion(id => id.Value, value => new HandoffId(value));
        builder.Property(x => x.HandoffVersion).HasColumnName("handoff_version");
        builder.Property(x => x.Recipient).HasColumnName("recipient").HasMaxLength(128).IsRequired();
        builder.Property(x => x.AcknowledgedAt).HasColumnName("acknowledged_at");
        builder.HasOne<Handoff>().WithMany().HasForeignKey(x => x.HandoffId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.HandoffId, x.HandoffVersion, x.Recipient }).IsUnique().HasDatabaseName("ux_handoff_receipts_version_recipient");
    }
}

internal sealed class ReconciliationStateConfiguration : IEntityTypeConfiguration<ReconciliationState>
{
    public void Configure(EntityTypeBuilder<ReconciliationState> builder)
    {
        builder.ToTable("reconciliation_state", t =>
        {
            t.HasCheckConstraint("ck_reconciliation_state_single_row", "id = 1");
            t.HasCheckConstraint("ck_reconciliation_state_status", "status IN ('pending','applied')");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.IndexGeneration).HasColumnName("index_generation");
        builder.Property(x => x.LastAppliedSequence).HasColumnName("last_applied_sequence");
        builder.Property(x => x.AppliedAt).HasColumnName("applied_at");
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
        builder.Property(x => x.DatabaseIdentity).HasColumnName("database_identity").HasMaxLength(128);
        builder.HasData(new ReconciliationState { Id = ReconciliationState.SingleRowId, LastAppliedSequence = 0, Status = ReconciliationState.Pending });
    }
}
