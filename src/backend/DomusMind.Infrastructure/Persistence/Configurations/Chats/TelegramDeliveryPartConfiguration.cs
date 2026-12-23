using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Infrastructure.Persistence.Configurations.Chats;

public sealed class TelegramDeliveryPartConfiguration : IEntityTypeConfiguration<TelegramDeliveryPartRecord>
{
    public void Configure(EntityTypeBuilder<TelegramDeliveryPartRecord> b)
    {
        b.ToTable("telegram_delivery_parts"); b.HasKey(x => new { x.ExecutionId, x.Index });
        b.Property(x => x.ExecutionId).HasColumnName("execution_id");
        b.Property(x => x.Index).HasColumnName("index");
        b.Property(x => x.State).HasColumnName("state").HasMaxLength(24);
        b.Property(x => x.ClaimId).HasColumnName("claim_id");
        b.Property(x => x.AttemptedAtUtc).HasColumnName("attempted_at_utc");
        b.Property(x => x.MessageId).HasColumnName("message_id");
        b.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(64);
        b.Property(x => x.AttemptCount).HasColumnName("attempt_count");
        b.Property(x => x.NextAttemptAtUtc).HasColumnName("next_attempt_at_utc");
        b.Property(x => x.KeyboardCiphertext).HasColumnName("keyboard_ciphertext");
        b.Property(x => x.KeyboardExpiresAtUtc).HasColumnName("keyboard_expires_at_utc");
        b.Property(x => x.KeyboardRetirementAttemptedAtUtc).HasColumnName("keyboard_retirement_attempted_at_utc");
        b.Property(x => x.Revision).HasColumnName("revision").IsConcurrencyToken();
        b.HasOne<TelegramExecutionRecord>().WithMany().HasForeignKey(x => x.ExecutionId).OnDelete(DeleteBehavior.Cascade);
    }
}
