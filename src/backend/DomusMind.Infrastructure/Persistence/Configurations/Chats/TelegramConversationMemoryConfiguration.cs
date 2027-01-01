using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Infrastructure.Persistence.Configurations.Chats;

internal sealed class TelegramMemoryNotice
{
    public Guid[]? DisclosedChildren { get; set; }
    public Guid PairingId { get; set; }
    public long Generation { get; set; }
    public long MessageId { get; set; }
}

internal sealed class TelegramRecentMessage
{
    public Guid PairingId { get; set; }
    public long Generation { get; set; }
    public long MessageId { get; set; }
    public long? SenderId { get; set; }
    public DateTime SentAtUtc { get; set; }
    public string Body { get; set; } = "";
}

internal sealed class TelegramConversationTurn
{
    public Guid FamilyId { get; set; }
    public long BotId { get; set; }
    public long ChatId { get; set; }
    public Guid? AuthorPersonId { get; set; }
    public Guid[]? DisclosedChildren { get; set; }
    public Guid ExecutionId { get; set; }
    public Guid PairingId { get; set; }
    public long Generation { get; set; }
    public Guid BindingId { get; set; }
    public long BindingRevision { get; set; }
    public long MessageId { get; set; }
    public DateTime SentAtUtc { get; set; }
    public long? RepliedToBotMessageId { get; set; }
    public string Request { get; set; } = "";
    public string? Answer { get; set; }
    public bool Proposal { get; set; }
}

internal sealed class TelegramConversationMemoryConfiguration :
    IEntityTypeConfiguration<TelegramMemoryNotice>, IEntityTypeConfiguration<TelegramRecentMessage>,
    IEntityTypeConfiguration<TelegramConversationTurn>
{
    public void Configure(EntityTypeBuilder<TelegramMemoryNotice> b)
    {
        b.ToTable("telegram_memory_notices");
        b.HasKey(x => x.PairingId);
        b.Property(x => x.PairingId).HasColumnName("pairing_id");
        b.Property(x => x.Generation).HasColumnName("generation");
        b.Property(x => x.MessageId).HasColumnName("message_id");
        b.HasOne<TelegramPairingRecord>().WithMany().HasForeignKey(x => x.PairingId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<TelegramRecentMessage> b)
    {
        b.ToTable("telegram_recent_messages");
        b.HasKey(x => new { x.PairingId, x.MessageId });
        b.Property(x => x.PairingId).HasColumnName("pairing_id");
        b.Property(x => x.Generation).HasColumnName("generation");
        b.Property(x => x.MessageId).HasColumnName("message_id");
        b.Property(x => x.SenderId).HasColumnName("sender_id");
        b.Property(x => x.SentAtUtc).HasColumnName("sent_at_utc");
        b.Property(x => x.Body).HasColumnName("body");
        b.HasOne<TelegramPairingRecord>().WithMany().HasForeignKey(x => x.PairingId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<TelegramConversationTurn> b)
    {
        b.ToTable("telegram_conversation_history");
        b.HasKey(x => x.ExecutionId);
        b.HasIndex(x => new { x.PairingId, x.Generation, x.BindingId, x.BindingRevision, x.MessageId });
        b.HasIndex(x => new { x.FamilyId, x.BotId, x.ChatId });
    }
}
