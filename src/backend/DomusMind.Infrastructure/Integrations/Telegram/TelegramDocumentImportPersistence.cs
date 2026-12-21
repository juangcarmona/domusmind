using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed class TelegramDocumentImportPersistence : IEntityTypeConfiguration<TelegramDocumentImportRecord>
{
    public void Configure(EntityTypeBuilder<TelegramDocumentImportRecord> builder)
    {
        builder.ToTable("telegram_document_imports");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.DocumentRequestId).HasColumnName("document_request_id");
        builder.Property(x => x.ProcessOwnerId).HasColumnName("process_owner_id");
        builder.Property(x => x.DocumentId).HasColumnName("document_id");
        builder.Property(x => x.FamilyId).HasColumnName("family_id");
        builder.Property(x => x.UserId).HasColumnName("user_id");
        builder.Property(x => x.PersonId).HasColumnName("person_id");
        builder.Property(x => x.PairingId).HasColumnName("pairing_id");
        builder.Property(x => x.BindingId).HasColumnName("binding_id");
        builder.Property(x => x.RosterBindingIds).HasColumnName("roster_binding_ids");
        builder.Property(x => x.BotId).HasColumnName("bot_id");
        builder.Property(x => x.UpdateId).HasColumnName("update_id");
        builder.Property(x => x.ChatId).HasColumnName("chat_id");
        builder.Property(x => x.SourceMessageId).HasColumnName("source_message_id");
        builder.Property(x => x.Bytes).HasColumnName("bytes");
        builder.Property(x => x.PairingGeneration).HasColumnName("pairing_generation");
        builder.Property(x => x.BindingRevision).HasColumnName("binding_revision");
        builder.Property(x => x.StreamEpoch).HasColumnName("stream_epoch");
        builder.Property(x => x.ShareWithFamily).HasColumnName("share_with_family");
        builder.Property(x => x.AllowGroupSearch).HasColumnName("allow_group_search");
        builder.Property(x => x.CapturedAtUtc).HasColumnName("captured_at_utc");
        builder.Property(x => x.State).HasColumnName("state").HasMaxLength(24);
        builder.Property(x => x.IndexState).HasColumnName("index_state").HasMaxLength(16);
        builder.Property(x => x.IndexLastObservedAtUtc).HasColumnName("index_last_observed_at_utc");
        builder.Property(x => x.SaveLeaseUntilUtc).HasColumnName("save_lease_until_utc");
        builder.Property(x => x.SaveAttempts).HasColumnName("save_attempts");
        builder.Property(x => x.ExpiresAtUtc).HasColumnName("expires_at_utc");
        builder.Property(x => x.Payload).HasColumnName("payload");
        builder.HasIndex(x => new { x.BotId, x.UpdateId }).IsUnique();
        builder.HasIndex(x => new { x.BotId, x.ChatId, x.SourceMessageId }).IsUnique();
        builder.HasIndex(x => new { x.FamilyId, x.UserId, x.ExpiresAtUtc });
        builder.HasIndex(x => x.ExpiresAtUtc);
        builder.HasIndex(x => new { x.ProcessOwnerId, x.State, x.CapturedAtUtc });
    }
}

internal sealed class TelegramDocumentImportFence(DomusMindDbContext db) : ITelegramDocumentImportFence
{
    public async Task LockAsync(TelegramDocumentImportRecord intent, TelegramImportAuthority authority, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Import authorization requires the document write transaction.");

        // Match receiver lock order. These are short locks after the live remote audience check and staging.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT bot_id FROM telegram_streams WHERE bot_id = {intent.BotId} FOR SHARE", ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM telegram_pairings WHERE id = {intent.PairingId} FOR SHARE", ct);
        var bindingIds = authority.Roster.Select(x => x.Id).ToArray();
        var userIds = authority.Roster.Select(x => x.UserId).Append(authority.ManagerUserId).Distinct().ToArray();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM telegram_identity_bindings WHERE id = ANY({bindingIds}) ORDER BY id FOR SHARE", ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT \"UserId\" FROM auth_users WHERE \"UserId\" = ANY({userIds}) ORDER BY \"UserId\" FOR SHARE", ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM family_members WHERE auth_user_id = ANY({userIds}) ORDER BY id FOR SHARE", ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT user_id FROM user_family_access WHERE user_id = ANY({userIds}) AND family_id = {intent.FamilyId} ORDER BY user_id FOR SHARE", ct);
    }
}
