using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Platform.Persistence;

internal sealed class WorkTriggerConfiguration : IEntityTypeConfiguration<WorkTrigger>
{
    public void Configure(EntityTypeBuilder<WorkTrigger> builder)
    {
        builder.ToTable("work_triggers", table =>
        {
            table.HasCheckConstraint("ck_work_triggers_state", "state IN ('disabled','enabled','paused','removed')");
            table.HasCheckConstraint("ck_work_triggers_weekly_at_local",
                "weekly_at_local IS NULL OR (array_ndims(weekly_at_local) = 1 AND array_lower(weekly_at_local, 1) = 1 AND cardinality(weekly_at_local) = 7 AND cardinality(array_remove(weekly_at_local, NULL)) > 0)");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").HasConversion(id => id.Value, v => new TriggerId(v)).ValueGeneratedNever();
        builder.Property(x => x.HouseholdId).HasColumnName("household_id");
        builder.Property(x => x.Job).HasColumnName("job").HasMaxLength(64).IsRequired();
        builder.Property(x => x.SourceModule).HasColumnName("source_module").HasMaxLength(64).IsRequired();
        builder.Property(x => x.SourceRecordId).HasColumnName("source_record_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.AtLocal).HasColumnName("at_local");
        builder.Property(x => x.WeeklyAtLocal).HasColumnName("weekly_at_local");
        builder.Property(x => x.Assignment).HasColumnName("assignment").HasColumnType("jsonb");
        builder.Property(x => x.TimeZoneId).HasColumnName("time_zone_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.State).HasColumnName("state").HasMaxLength(16).IsRequired();
        builder.Property(x => x.Revision).HasColumnName("revision").IsConcurrencyToken();
        builder.Property(x => x.DefinitionRevision).HasColumnName("definition_revision");
        builder.Property(x => x.OwnerId).HasColumnName("owner_id");
        builder.Property(x => x.PreviousOwnerId).HasColumnName("previous_owner_id");
        builder.Property(x => x.SourceGranted).HasColumnName("source_granted");
        builder.Property(x => x.ExecutionGranted).HasColumnName("execution_granted");
        builder.Property(x => x.PublicationGranted).HasColumnName("publication_granted");
        builder.Property(x => x.LocalDateFence).HasColumnName("local_date_fence");
        builder.Property(x => x.EnabledAt).HasColumnName("enabled_at");
        builder.Property(x => x.SummarisedVersion).HasColumnName("summarised_version").HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasColumnName("created_by");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        builder.Ignore(x => x.IsRemoved);
        builder.HasIndex(x => new { x.HouseholdId, x.State }).HasDatabaseName("ix_work_triggers_household_state");
    }
}

internal sealed class TriggerOccurrenceConfiguration : IEntityTypeConfiguration<TriggerOccurrence>
{
    public void Configure(EntityTypeBuilder<TriggerOccurrence> builder)
    {
        builder.ToTable("trigger_occurrences", t =>
        {
            t.HasCheckConstraint("ck_trigger_occurrences_origin", "origin IN ('scheduled','manual','retry')");
            t.HasCheckConstraint("ck_trigger_occurrences_status", "status IN ('pending','running','completed','did_not_run','skipped')");
            t.HasCheckConstraint("ck_trigger_occurrences_delivery", "delivery IN ('none','claimed','delivered','failed','uncertain')");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").HasConversion(id => id.Value, v => new OccurrenceId(v)).ValueGeneratedNever();
        builder.Property(x => x.TriggerId).HasColumnName("trigger_id").HasConversion(id => id.Value, v => new TriggerId(v));
        builder.Property(x => x.HouseholdId).HasColumnName("household_id");
        builder.Property(x => x.Origin).HasColumnName("origin").HasMaxLength(16).IsRequired();
        builder.Property(x => x.Key).HasColumnName("key").HasMaxLength(80).IsRequired();
        builder.Property(x => x.LocalDate).HasColumnName("local_date");
        builder.Property(x => x.DueAt).HasColumnName("due_at");
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
        builder.Property(x => x.Result).HasColumnName("result").HasMaxLength(32);
        builder.Property(x => x.Cause).HasColumnName("cause").HasMaxLength(64);
        builder.Property(x => x.OwnerId).HasColumnName("owner_id");
        builder.Property(x => x.DefinitionRevision).HasColumnName("definition_revision");
        builder.Property(x => x.RequestedBy).HasColumnName("requested_by");
        builder.Property(x => x.RetryOf).HasColumnName("retry_of");
        builder.Property(x => x.SourceGranted).HasColumnName("source_granted");
        builder.Property(x => x.ExecutionGranted).HasColumnName("execution_granted");
        builder.Property(x => x.PublicationGranted).HasColumnName("publication_granted");
        builder.Property(x => x.WorkItemId).HasColumnName("work_item_id");
        builder.Property(x => x.SourceVersion).HasColumnName("source_version").HasMaxLength(128);
        builder.Property(x => x.Draft).HasColumnName("draft");
        builder.Property(x => x.Delivery).HasColumnName("delivery").HasMaxLength(16).IsRequired();
        builder.Property(x => x.DeliveryCause).HasColumnName("delivery_cause").HasMaxLength(64);
        builder.Property(x => x.Revision).HasColumnName("revision").IsConcurrencyToken();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        builder.Property(x => x.CompletedAt).HasColumnName("completed_at");
        builder.Property(x => x.MissedNoticeHandledAt).HasColumnName("missed_notice_handled_at");
        builder.Ignore(x => x.IsActive);
        builder.HasOne<WorkTrigger>().WithMany().HasForeignKey(x => x.TriggerId).OnDelete(DeleteBehavior.Cascade);
        // The once-only rule: one occurrence per trigger and slot, whatever process or owner creates it.
        builder.HasIndex(x => new { x.TriggerId, x.Key }).IsUnique().HasDatabaseName("ux_trigger_occurrences_trigger_key");
        // Two occurrences of one trigger never run together.
        builder.HasIndex(x => x.TriggerId).IsUnique().HasFilter("status IN ('pending','running')").HasDatabaseName("ux_trigger_occurrences_one_active");
        builder.HasIndex(x => new { x.HouseholdId, x.Status }).HasDatabaseName("ix_trigger_occurrences_household_status");
    }
}
