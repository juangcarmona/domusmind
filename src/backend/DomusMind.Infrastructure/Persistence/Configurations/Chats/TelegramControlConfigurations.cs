using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Infrastructure.Persistence.Configurations.Chats;

public sealed class TelegramPairingConfiguration : IEntityTypeConfiguration<TelegramPairingRecord>
{
    public void Configure(EntityTypeBuilder<TelegramPairingRecord> b)
    {
        b.ToTable("telegram_pairings"); b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.FamilyId).HasColumnName("family_id");
        b.Property(x => x.BotId).HasColumnName("bot_id");
        b.Property(x => x.BotUsername).HasColumnName("bot_username").HasMaxLength(32);
        b.Property(x => x.ChatId).HasColumnName("chat_id");
        b.Property(x => x.ChatTitle).HasColumnName("chat_title").HasMaxLength(256);
        b.Property(x => x.State).HasColumnName("state").HasMaxLength(16);
        b.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(64);
        b.Property(x => x.ManagerUserId).HasColumnName("manager_user_id");
        b.Property(x => x.Generation).HasColumnName("generation");
        b.Property(x => x.Revision).HasColumnName("revision").IsConcurrencyToken();
        b.Property(x => x.ShoppingAuthorizerUserId).HasColumnName("shopping_authorizer_user_id");
        b.Property(x => x.ShoppingConsentGeneration).HasColumnName("shopping_consent_generation");
        b.Property(x => x.ShoppingConsentRevision).HasColumnName("shopping_consent_revision");
        b.Property(x => x.FamilyActionAuthorizerUserId).HasColumnName("family_action_authorizer_user_id");
        b.Property(x => x.FamilyActionConsentGeneration).HasColumnName("family_action_consent_generation");
        b.Property(x => x.FamilyActionConsentRevision).HasColumnName("family_action_consent_revision");
        b.Property(x => x.FamilyActionDisclosureRevision).HasColumnName("family_action_disclosure_revision");
        b.Property(x => x.DocumentAnswerAuthorizerUserId).HasColumnName("document_answer_authorizer_user_id");
        b.Property(x => x.DocumentAnswerConsentGeneration).HasColumnName("document_answer_consent_generation");
        b.Property(x => x.DocumentAnswerConsentRevision).HasColumnName("document_answer_consent_revision");
        b.Property(x => x.DocumentAnswerDisclosureRevision).HasColumnName("document_answer_disclosure_revision");
        b.Property(x => x.EvidenceEpoch).HasColumnName("evidence_epoch");
        b.Property(x => x.AttestedBindingIdsJson).HasColumnName("attested_binding_ids");
        b.Property(x => x.AttestedAtUtc).HasColumnName("attested_at_utc");
        b.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc");
        b.Property(x => x.RevokedAtUtc).HasColumnName("revoked_at_utc");
        b.HasIndex(x => x.FamilyId).IsUnique().HasFilter("\"state\" <> 'Revoked'");
        b.HasIndex(x => x.ChatId).IsUnique().HasFilter("\"state\" <> 'Revoked'");
    }
}

public sealed class TelegramDisconnectedConversationConfiguration : IEntityTypeConfiguration<TelegramDisconnectedConversation>
{
    public void Configure(EntityTypeBuilder<TelegramDisconnectedConversation> b)
    {
        b.ToTable("telegram_disconnected_conversations");
        b.HasKey(x => x.PairingId);
        b.HasIndex(x => x.FamilyId);
    }
}

public sealed class TelegramBindingConfiguration : IEntityTypeConfiguration<TelegramIdentityBindingRecord>
{
    public void Configure(EntityTypeBuilder<TelegramIdentityBindingRecord> b)
    {
        b.ToTable("telegram_identity_bindings"); b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.PairingId).HasColumnName("pairing_id");
        b.Property(x => x.FamilyId).HasColumnName("family_id");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.PersonId).HasColumnName("person_id");
        b.Property(x => x.BotId).HasColumnName("bot_id");
        b.Property(x => x.TelegramUserId).HasColumnName("telegram_user_id");
        b.Property(x => x.Revision).HasColumnName("revision").IsConcurrencyToken();
        b.Property(x => x.HistoryStartGeneration).HasColumnName("history_start_generation");
        b.Property(x => x.ProvedAtUtc).HasColumnName("proved_at_utc");
        b.Property(x => x.RevokedAtUtc).HasColumnName("revoked_at_utc");
        b.HasOne<TelegramPairingRecord>().WithMany().HasForeignKey(x => x.PairingId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.BotId, x.TelegramUserId }).IsUnique().HasFilter("\"revoked_at_utc\" IS NULL");
        b.HasIndex(x => new { x.BotId, x.UserId }).IsUnique().HasFilter("\"revoked_at_utc\" IS NULL");
    }
}

public sealed class TelegramChallengeConfiguration : IEntityTypeConfiguration<TelegramBindingChallengeRecord>
{
    public void Configure(EntityTypeBuilder<TelegramBindingChallengeRecord> b)
    {
        b.ToTable("telegram_binding_challenges"); b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.PairingId).HasColumnName("pairing_id");
        b.Property(x => x.FamilyId).HasColumnName("family_id");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.NonceHash).HasColumnName("nonce_hash").HasMaxLength(64);
        b.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc");
        b.Property(x => x.ExpiresAtUtc).HasColumnName("expires_at_utc");
        b.Property(x => x.ObservedTelegramUserId).HasColumnName("observed_telegram_user_id");
        b.Property(x => x.ObservedUpdateId).HasColumnName("observed_update_id");
        b.Property(x => x.ObservedAtUtc).HasColumnName("observed_at_utc");
        b.Property(x => x.IsClosed).HasColumnName("is_closed");
        b.Property(x => x.Revision).HasColumnName("revision").IsConcurrencyToken();
        b.HasOne<TelegramPairingRecord>().WithMany().HasForeignKey(x => x.PairingId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.NonceHash).IsUnique();
        b.HasIndex(x => new { x.PairingId, x.UserId }).IsUnique().HasFilter("\"is_closed\" = false");
        b.HasIndex(x => x.ExpiresAtUtc);
    }
}

public sealed class TelegramAuditConfiguration : IEntityTypeConfiguration<TelegramSecurityAuditRecord>
{
    public void Configure(EntityTypeBuilder<TelegramSecurityAuditRecord> b)
    {
        b.ToTable("telegram_security_audit"); b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.PairingId).HasColumnName("pairing_id");
        b.Property(x => x.BindingId).HasColumnName("binding_id");
        b.Property(x => x.GrantId).HasColumnName("grant_id");
        b.Property(x => x.JobId).HasColumnName("job_id");
        b.Property(x => x.ActorUserId).HasColumnName("actor_user_id");
        b.Property(x => x.Action).HasColumnName("action").HasMaxLength(48);
        b.Property(x => x.AtUtc).HasColumnName("at_utc");
        b.HasIndex(x => new { x.PairingId, x.ActorUserId, x.Action, x.AtUtc });
        b.HasIndex(x => x.BindingId);
    }
}
