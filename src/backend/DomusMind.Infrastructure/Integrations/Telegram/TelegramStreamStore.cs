using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramStreamStore(DomusMindDbContext db, TimeProvider clock, IOptions<TelegramOptions>? options = null) : ITelegramStreamEvidence
{
    public async Task<TelegramStreamEvidence> ReadAsync(long botId, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return await db.Set<TelegramStreamRecord>().AsNoTracking().Where(x => x.BotId == botId)
            .Select(x => new TelegramStreamEvidence(x.IsContinuous && x.LeaseExpiresAtUtc > now
                && x.LastPollAtUtc >= now.AddSeconds(-60), x.Epoch)).SingleOrDefaultAsync(ct) ?? new(false, 0);
    }

    public async Task<TelegramStreamRecord?> AcquireAsync(long botId, Guid owner, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO telegram_streams (bot_id, owner_id, epoch, next_offset, time_floor_utc, lease_expires_at_utc, is_continuous)
            VALUES ({botId}, {Guid.Empty}, 0, 0, {now}, {now}, false) ON CONFLICT (bot_id) DO NOTHING
            """, ct);
        var stream = await LockAsync(botId, ct);
        if (stream.LeaseExpiresAtUtc > now && stream.OwnerId != owner) return null;
        if (stream.OwnerId != owner || stream.LeaseExpiresAtUtc <= now)
        {
            var previousEpoch = stream.Epoch;
            var recover = options?.Value.RecoverVerifiedAudienceAfterRestart == true && stream.Epoch > 0
                && stream.NextOffset >= 0 && (stream.LastPollAtUtc is null || stream.LastPollAtUtc <= now)
                && (stream.IsContinuous && stream.Fault is null
                    || stream.Fault == "receiver_restarted" || stream.Fault == "receiver_unavailable"
                    || stream.Fault == "receiver_lease_lost");
            stream.Epoch++; stream.OwnerId = owner;
            // Telegram can choose a new update-id sequence after a week without updates.
            // The new time floor and durable execution identities still prevent stale effects.
            if (!recover || stream.LastPollAtUtc < now.AddDays(-7)) stream.NextOffset = 0;
            stream.TimeFloorUtc = now; stream.IsContinuous = false; stream.LastPollAtUtc = null;
            stream.Fault = "receiver_restarted";
            if (recover)
            {
                // A failed/interrupted technical check is resumable; it is not new human consent.
                await db.Set<TelegramPairingRecord>().Where(x => x.BotId == botId && x.State == "RecoveryPending"
                        && (x.Reason == "receiver_revalidating" || x.Reason == "receiver_revalidating_legacy"))
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.EvidenceEpoch, previousEpoch)
                        .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
                await db.Set<TelegramPairingRecord>().Where(x => x.BotId == botId && x.State == "Verified"
                    && x.EvidenceEpoch == previousEpoch && x.AttestedAtUtc != null)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "RecoveryPending")
                        .SetProperty(x => x.Reason, "receiver_revalidating")
                        .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
                await db.Set<TelegramPairingRecord>().Where(x => x.BotId == botId && x.State == "Verified")
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Paused")
                        .SetProperty(x => x.Reason, "receiver_evidence_changed")
                        .SetProperty(x => x.Generation, x => x.Generation + 1)
                        .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
                // Upgrade the previous implementation's technical pause, retaining its
                // monotonic generation. Existing authority is rebound only after live checks.
                await db.Set<TelegramPairingRecord>().Where(x => x.BotId == botId && x.State == "Paused"
                        && x.Reason == "receiver_restarted" && x.AttestedAtUtc != null && x.Generation > 1)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "RecoveryPending")
                        .SetProperty(x => x.Reason, "receiver_revalidating_legacy")
                        .SetProperty(x => x.EvidenceEpoch, previousEpoch)
                        .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
            }
            else await PausePairingsAsync(botId, "receiver_restarted", ct);
        }
        stream.LeaseExpiresAtUtc = now.AddSeconds(60);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return stream;
    }

    public Task<int> RenewAsync(long botId, Guid owner, long epoch, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return db.Set<TelegramStreamRecord>().Where(x => x.BotId == botId && x.OwnerId == owner
            && x.Epoch == epoch && x.LeaseExpiresAtUtc > now)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LeaseExpiresAtUtc, now.AddSeconds(60)), ct);
    }

    public async Task FaultAsync(long botId, Guid owner, long epoch, string reason, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var stream = await LockAsync(botId, ct);
        if (stream.OwnerId != owner || stream.Epoch != epoch) return;
        stream.IsContinuous = false; stream.Fault = reason;
        if (options?.Value.RecoverVerifiedAudienceAfterRestart == true
            && reason is "receiver_unavailable" or "receiver_lease_lost")
            await db.Set<TelegramPairingRecord>().Where(x => x.BotId == botId && x.State == "Verified"
                    && x.AttestedAtUtc != null && x.EvidenceEpoch == epoch)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "RecoveryPending")
                    .SetProperty(x => x.Reason, "receiver_revalidating")
                    .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
        else await PausePairingsAsync(botId, reason, ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }

    public Task<TelegramStreamRecord> LockAsync(long botId, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        return db.Set<TelegramStreamRecord>()
            .FromSqlInterpolated($"SELECT * FROM telegram_streams WHERE bot_id = {botId} FOR UPDATE").SingleAsync(ct);
    }

    public bool Owns(TelegramStreamRecord stream, Guid owner, long epoch) => stream.OwnerId == owner
        && stream.Epoch == epoch && stream.LeaseExpiresAtUtc > clock.GetUtcNow().UtcDateTime;

    public Task<int> PausePairingsAsync(long botId, string reason, CancellationToken ct) =>
        db.Set<TelegramPairingRecord>().Where(x => x.BotId == botId && x.State != "Revoked"
                && (x.State != "Paused" || reason == "receiver_conflict"
                    && (x.Reason == "receiver_restarted" || x.Reason == "receiver_unavailable" || x.Reason == "receiver_lease_lost")))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Paused").SetProperty(x => x.Reason, reason)
                .SetProperty(x => x.Generation, x => x.Generation + 1)
                .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
}
