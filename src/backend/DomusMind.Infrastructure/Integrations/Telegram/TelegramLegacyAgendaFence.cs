using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed class TelegramLegacyAgendaFence(DomusMindDbContext db, TelegramStreamStore streams, TimeProvider clock)
    : ITelegramAgendaSettingsFence
{
    public async Task<ITelegramAgendaSettingsTransaction> BeginAsync(TelegramPairingRecord pairing, Guid? legacyJobId,
        IReadOnlyList<Guid> managerIds, Guid[] bindingIds, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            // The scheduler and delivery claim already serialize on the bot stream before claiming a job.
            if (!await db.Set<TelegramStreamRecord>().AsNoTracking().AnyAsync(x => x.BotId == pairing.BotId, ct))
                throw new TelegramOperationException("audience_unverified");
            var stream = await streams.LockAsync(pairing.BotId, ct);
            var now = clock.GetUtcNow().UtcDateTime;
            if (stream.Epoch != pairing.EvidenceEpoch || !stream.IsContinuous
                || stream.LeaseExpiresAtUtc <= now || stream.LastPollAtUtc is not { } last || last < now.AddSeconds(-60))
                throw new TelegramOperationException("audience_unverified");

            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM telegram_pairings WHERE id = {pairing.Id} FOR UPDATE", ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                SELECT id FROM telegram_publication_jobs WHERE family_id = {pairing.FamilyId}
                AND (id = {legacyJobId ?? Guid.Empty} OR (pairing_id = {pairing.Id} AND is_shared_agenda_schedule))
                ORDER BY id FOR UPDATE
                """, ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM telegram_read_grants WHERE pairing_id = {pairing.Id} AND expires_at_utc IS NULL AND revoked_at_utc IS NULL FOR SHARE", ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM family.families WHERE id = {pairing.FamilyId} FOR SHARE", ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM telegram_identity_bindings WHERE pairing_id = {pairing.Id} AND id = ANY({bindingIds}) ORDER BY id FOR SHARE", ct);
            var members = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking()
                .Where(x => x.PairingId == pairing.Id && bindingIds.Contains(x.Id)).Select(x => x.UserId).ToListAsync(ct);
            var users = managerIds.Concat(members).Distinct().Order().ToArray();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""SELECT "UserId" FROM auth_users WHERE "UserId" = ANY({users}) ORDER BY "UserId" FOR SHARE""", ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM family.family_members WHERE family_id = {pairing.FamilyId} AND auth_user_id = ANY({users}) ORDER BY id FOR SHARE", ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT user_id FROM user_family_access WHERE user_id = ANY({users}) AND family_id = {pairing.FamilyId} ORDER BY user_id FOR SHARE", ct);
            return new Transaction(transaction);
        }
        catch (PostgresException ex) when (ex.SqlState is PostgresErrorCodes.DeadlockDetected or PostgresErrorCodes.SerializationFailure)
        {
            await transaction.DisposeAsync();
            throw new TelegramOperationException("configuration_changed");
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    private sealed class Transaction(IDbContextTransaction transaction) : ITelegramAgendaSettingsTransaction
    {
        public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
