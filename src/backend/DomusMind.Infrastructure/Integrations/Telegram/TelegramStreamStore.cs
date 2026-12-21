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
                && stream.IsContinuous && stream.Fault is null && stream.NextOffset >= 0
                && stream.LastPollAtUtc >= now.AddSeconds(-120) && stream.LastPollAtUtc <= now;
            stream.Epoch++; stream.OwnerId = owner;
            if (!recover) stream.NextOffset = 0;
            stream.TimeFloorUtc = now; stream.IsContinuous = false; stream.LastPollAtUtc = null;
            stream.Fault = "receiver_restarted";
            if (recover)
            {
                // An interrupted revalidation is not a previously verified audience.
                await db.Set<TelegramPairingRecord>().Where(x => x.BotId == botId && x.State == "RecoveryPending")
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Paused")
                        .SetProperty(x => x.Reason, "receiver_restarted")
                        .SetProperty(x => x.Generation, x => x.Generation + 1)
                        .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
                // Preserve consent only while fresh evidence for the same roster is re-established.
                await db.Set<TelegramPairingRecord>().Where(x => x.BotId == botId && x.State == "Verified"
                    && x.EvidenceEpoch == previousEpoch && x.AttestedAtUtc != null)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "RecoveryPending")
                        .SetProperty(x => x.Reason, "receiver_revalidating")
                        .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
                await db.Set<TelegramPairingRecord>().Where(x => x.BotId == botId && x.State == "Verified")
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Paused")
                        .SetProperty(x => x.Reason, "receiver_restarted")
                        .SetProperty(x => x.Generation, x => x.Generation + 1)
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
        await PausePairingsAsync(botId, reason, ct);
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
        db.Set<TelegramPairingRecord>().Where(x => x.BotId == botId && x.State != "Revoked")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Paused").SetProperty(x => x.Reason, reason)
                .SetProperty(x => x.Generation, x => x.Generation + 1)
                .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
}
