using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DomusMind.Application.Features.Chats.Telegram;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed class TelegramShoppingProposal
{
    public Guid Id { get; set; }
    public Guid OriginExecutionId { get; set; }
    public Guid PairingId { get; set; }
    public Guid FamilyId { get; set; }
    public long BotId { get; set; }
    public long ChatId { get; set; }
    public long PairingGeneration { get; set; }
    public long ConsentRevision { get; set; }
    public long StreamEpoch { get; set; }
    public Guid BindingId { get; set; }
    public long BindingRevision { get; set; }
    public Guid UserId { get; set; }
    public Guid PersonId { get; set; }
    public Guid ListId { get; set; }
    public bool IsFamilyAction { get; set; }
    public long? PlanNoticeRevision { get; set; }
    public Guid? CreatedPlanId { get; set; }
    public Guid? ChangedPlanId { get; set; }
    public string CodeDigest { get; set; } = "";
    public byte[]? Ciphertext { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public Guid? DecisionExecutionId { get; set; }
    public Guid? AddedItemId { get; set; }
    public string? ShoppingResult { get; set; }
    public Guid[]? ShoppingItemIds { get; set; }

    /// <summary>The products that this change touched, with the time of their last change right after it. A later time means that somebody changed them.</summary>
    public Guid[]? UndoItemIds { get; set; }
    public DateTime[]? UndoItemVersions { get; set; }
    public Guid? UndoExecutionId { get; set; }

    /// <summary>The removed products as they were, kept for a day so that they can be put back.</summary>
    public string? UndoRemoved { get; set; }

    public bool BelongsTo(TelegramExecutionRecord execution, TelegramIdentityBindingRecord actor) =>
        PairingId == execution.PairingId && FamilyId == execution.FamilyId && BotId == execution.BotId
        && ChatId == execution.ChatId && PairingGeneration == execution.PairingGeneration
        && ConsentRevision == execution.GrantRevision && StreamEpoch == execution.StreamEpoch
        && IsFamilyAction == execution.IsFamilyAction
        && BindingId == execution.BindingId && BindingRevision == execution.BindingRevision
        && UserId == actor.UserId && PersonId == actor.PersonId;
}

internal sealed class TelegramShoppingProposalConfiguration : IEntityTypeConfiguration<TelegramShoppingProposal>
{
    public void Configure(EntityTypeBuilder<TelegramShoppingProposal> builder)
    {
        builder.ToTable("telegram_shopping_proposals");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.OriginExecutionId).HasColumnName("origin_execution_id");
        builder.Property(x => x.PairingId).HasColumnName("pairing_id");
        builder.Property(x => x.FamilyId).HasColumnName("family_id");
        builder.Property(x => x.BotId).HasColumnName("bot_id");
        builder.Property(x => x.ChatId).HasColumnName("chat_id");
        builder.Property(x => x.PairingGeneration).HasColumnName("pairing_generation");
        builder.Property(x => x.ConsentRevision).HasColumnName("consent_revision");
        builder.Property(x => x.StreamEpoch).HasColumnName("stream_epoch");
        builder.Property(x => x.BindingId).HasColumnName("binding_id");
        builder.Property(x => x.BindingRevision).HasColumnName("binding_revision");
        builder.Property(x => x.UserId).HasColumnName("user_id");
        builder.Property(x => x.PersonId).HasColumnName("person_id");
        builder.Property(x => x.ListId).HasColumnName("list_id");
        builder.Property(x => x.IsFamilyAction).HasColumnName("is_family_action");
        builder.Property(x => x.PlanNoticeRevision).HasColumnName("plan_notice_revision");
        builder.Property(x => x.CreatedPlanId).HasColumnName("created_plan_id");
        builder.Property(x => x.ChangedPlanId).HasColumnName("changed_plan_id");
        builder.Property(x => x.CodeDigest).HasColumnName("code_digest").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Ciphertext).HasColumnName("ciphertext");
        builder.Property(x => x.ExpiresAtUtc).HasColumnName("expires_at_utc");
        builder.Property(x => x.DecisionExecutionId).HasColumnName("decision_execution_id");
        builder.Property(x => x.AddedItemId).HasColumnName("added_item_id");
        builder.Property(x => x.ShoppingResult).HasColumnName("shopping_result").HasMaxLength(16);
        builder.Property(x => x.ShoppingItemIds).HasColumnName("shopping_item_ids");
        builder.Property(x => x.UndoItemIds).HasColumnName("undo_item_ids");
        builder.Property(x => x.UndoItemVersions).HasColumnName("undo_item_versions");
        builder.Property(x => x.UndoExecutionId).HasColumnName("undo_execution_id");
        builder.Property(x => x.UndoRemoved).HasColumnName("undo_removed");
        builder.HasIndex(x => x.OriginExecutionId).IsUnique();
        builder.HasIndex(x => x.CodeDigest).IsUnique();
        builder.HasIndex(x => x.ExpiresAtUtc);
    }
}
