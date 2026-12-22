using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Infrastructure.Persistence.Configurations.Chats;

public sealed class TelegramStreamConfiguration : IEntityTypeConfiguration<TelegramStreamRecord>
{
    public void Configure(EntityTypeBuilder<TelegramStreamRecord> b)
    {
        b.ToTable("telegram_streams"); b.HasKey(x => x.BotId);
        b.Property(x => x.BotId).HasColumnName("bot_id").ValueGeneratedNever();
        b.Property(x => x.OwnerId).HasColumnName("owner_id");
        b.Property(x => x.Epoch).HasColumnName("epoch");
        b.Property(x => x.NextOffset).HasColumnName("next_offset");
        b.Property(x => x.TimeFloorUtc).HasColumnName("time_floor_utc");
        b.Property(x => x.LeaseExpiresAtUtc).HasColumnName("lease_expires_at_utc");
        b.Property(x => x.LastPollAtUtc).HasColumnName("last_poll_at_utc");
        b.Property(x => x.IsContinuous).HasColumnName("is_continuous");
        b.Property(x => x.Fault).HasColumnName("fault").HasMaxLength(64);
    }
}

public sealed class TelegramReadGrantConfiguration : IEntityTypeConfiguration<TelegramReadGrantRecord>
{
    public void Configure(EntityTypeBuilder<TelegramReadGrantRecord> b)
    {
        b.ToTable("telegram_read_grants"); b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.PairingId).HasColumnName("pairing_id");
        b.Property(x => x.FamilyId).HasColumnName("family_id");
        b.Property(x => x.AuthorizerUserId).HasColumnName("authorizer_user_id");
        b.Property(x => x.PairingGeneration).HasColumnName("pairing_generation");
        b.Property(x => x.Revision).HasColumnName("revision").IsConcurrencyToken();
        b.Property(x => x.CapabilitiesJson).HasColumnName("capabilities_json");
        b.Property(x => x.ResourceIdsJson).HasColumnName("resource_ids_json");
        b.Property(x => x.ReadTimeZone).HasColumnName("read_time_zone").HasMaxLength(128);
        b.Property(x => x.AllowInference).HasColumnName("allow_inference");
        b.Property(x => x.DisclosedHerdRevision).HasColumnName("disclosed_herd_revision").HasMaxLength(128);
        b.Property(x => x.DisclosedRouteRevision).HasColumnName("disclosed_route_revision").HasMaxLength(128);
        b.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc");
        b.Property(x => x.ExpiresAtUtc).HasColumnName("expires_at_utc");
        b.Property(x => x.RevokedAtUtc).HasColumnName("revoked_at_utc");
        b.HasIndex(x => x.PairingId, "IX_telegram_read_grants_pairing_id")
            .IsUnique().HasFilter("revoked_at_utc IS NULL AND expires_at_utc IS NOT NULL");
        b.HasIndex(x => x.PairingId, "IX_telegram_read_grants_shared_agenda")
            .IsUnique().HasFilter("revoked_at_utc IS NULL AND expires_at_utc IS NULL");
        b.HasOne<TelegramPairingRecord>().WithMany().HasForeignKey(x => x.PairingId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TelegramExecutionConfiguration : IEntityTypeConfiguration<TelegramExecutionRecord>
{
    public void Configure(EntityTypeBuilder<TelegramExecutionRecord> b)
    {
        b.ToTable("telegram_executions", t => {
            t.HasCheckConstraint("ck_telegram_execution_job", "job_id IS NULL OR (job_revision IS NOT NULL AND scheduled_local_date IS NOT NULL AND scheduled_local_time IS NOT NULL AND binding_id IS NULL)");
            t.HasCheckConstraint("ck_telegram_execution_document_search",
                "NOT is_document_search OR (job_id IS NULL AND binding_id IS NOT NULL AND grant_id = '00000000-0000-0000-0000-000000000000')");
            t.HasCheckConstraint("ck_telegram_execution_retries", "retry_count BETWEEN 0 AND 3");
        }); b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.PairingId).HasColumnName("pairing_id");
        b.Property(x => x.FamilyId).HasColumnName("family_id");
        b.Property(x => x.BotId).HasColumnName("bot_id");
        b.Property(x => x.UpdateId).HasColumnName("update_id");
        b.Property(x => x.ChatId).HasColumnName("chat_id");
        b.Property(x => x.ReplyToMessageId).HasColumnName("reply_to_message_id");
        b.Property(x => x.ProcessOwnerId).HasColumnName("process_owner_id");
        b.Property(x => x.SourceSentAtUtc).HasColumnName("source_sent_at_utc");
        b.Property(x => x.JobId).HasColumnName("job_id");
        b.Property(x => x.JobRevision).HasColumnName("job_revision");
        b.Property(x => x.ScheduledLocalDate).HasColumnName("scheduled_local_date");
        b.Property(x => x.ScheduledLocalTime).HasColumnName("scheduled_local_time");
        b.Property(x => x.DueAtUtc).HasColumnName("due_at_utc");
        b.Property(x => x.RetryCount).HasColumnName("retry_count");
        b.Property(x => x.BindingId).HasColumnName("binding_id");
        b.Property(x => x.IsShoppingAction).HasColumnName("is_shopping_action");
        b.Property(x => x.IsFamilyAction).HasColumnName("is_family_action");
        b.Property(x => x.IsFamilyPolicyRequest).HasColumnName("is_family_policy_request");
        b.Property(x => x.IsFamilyTimePrompt).HasColumnName("is_family_time_prompt");
        b.Property(x => x.FamilyTimePromptId).HasColumnName("family_time_prompt_id");
        b.Property(x => x.IsDocumentSearch).HasColumnName("is_document_search");
        b.Property(x => x.GrantId).HasColumnName("grant_id");
        b.Property(x => x.PairingGeneration).HasColumnName("pairing_generation");
        b.Property(x => x.BindingRevision).HasColumnName("binding_revision");
        b.Property(x => x.GrantRevision).HasColumnName("grant_revision");
        b.Property(x => x.StreamEpoch).HasColumnName("stream_epoch");
        b.Property(x => x.State).HasColumnName("state").HasMaxLength(24);
        b.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(64);
        b.Property(x => x.ReceivedAtUtc).HasColumnName("received_at_utc");
        b.Property(x => x.BodyExpiresAtUtc).HasColumnName("body_expires_at_utc");
        b.Property(x => x.InputCiphertext).HasColumnName("input_ciphertext");
        b.Property(x => x.ResultCiphertext).HasColumnName("result_ciphertext");
        b.Property(x => x.SpecialistSource).HasColumnName("specialist_source").HasMaxLength(40);
        b.Property(x => x.SpecialistExecutionId).HasColumnName("specialist_execution_id");
        b.Property(x => x.SpecialistModel).HasColumnName("specialist_model").HasMaxLength(200);
        b.Property(x => x.ClaimId).HasColumnName("claim_id");
        b.Property(x => x.ClaimExpiresAtUtc).HasColumnName("claim_expires_at_utc");
        b.Property(x => x.Revision).HasColumnName("revision").IsConcurrencyToken();
        b.HasIndex(x => new { x.BotId, x.UpdateId }).IsUnique().HasFilter("\"job_id\" IS NULL");
        b.HasIndex(x => new { x.FamilyId, x.JobId, x.ScheduledLocalDate, x.ScheduledLocalTime }).IsUnique()
            .HasFilter("\"job_id\" IS NOT NULL");
        b.HasIndex(x => new { x.State, x.ReceivedAtUtc });
        b.HasIndex(x => x.BodyExpiresAtUtc);
        // Metadata expires independently; identifiers are evidence, not ownership cascades.
    }
}
