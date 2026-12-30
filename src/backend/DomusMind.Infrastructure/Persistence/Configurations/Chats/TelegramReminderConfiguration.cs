using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Infrastructure.Persistence.Configurations.Chats;

public sealed class TelegramReminderConfiguration : IEntityTypeConfiguration<TelegramReminderRecord>
{
    public void Configure(EntityTypeBuilder<TelegramReminderRecord> b)
    {
        b.ToTable("telegram_reminders"); b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.FamilyId).HasColumnName("family_id");
        b.Property(x => x.PairingId).HasColumnName("pairing_id");
        b.Property(x => x.PlanId).HasColumnName("plan_id");
        b.Property(x => x.MinutesBefore).HasColumnName("minutes_before");
        b.Property(x => x.PlanStartsAt).HasColumnName("plan_starts_at").HasColumnType("timestamp without time zone");
        b.Property(x => x.QueuedAtUtc).HasColumnName("queued_at_utc");
        b.Property(x => x.State).HasColumnName("state").HasMaxLength(16);
        b.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(64);
        b.Property(x => x.RetryCount).HasColumnName("retry_count");
        b.Property(x => x.NextAttemptAtUtc).HasColumnName("next_attempt_at_utc");
        b.Property(x => x.ClaimedAtUtc).HasColumnName("claimed_at_utc");
        b.Property(x => x.MessageId).HasColumnName("message_id");
        b.HasIndex(x => new { x.PlanId, x.MinutesBefore, x.PlanStartsAt }).IsUnique();
        b.HasIndex(x => new { x.PairingId, x.State });
    }
}

public sealed class TelegramReminderScanConfiguration : IEntityTypeConfiguration<TelegramReminderScanRecord>
{
    public void Configure(EntityTypeBuilder<TelegramReminderScanRecord> b)
    {
        b.ToTable("telegram_reminder_scans"); b.HasKey(x => x.FamilyId);
        b.Property(x => x.FamilyId).HasColumnName("family_id").ValueGeneratedNever();
        b.Property(x => x.ScannedUntilUtc).HasColumnName("scanned_until_utc");
    }
}
