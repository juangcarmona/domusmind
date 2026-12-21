using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

// A fresh current-roster check renews technical evidence, never human consent.
public sealed class TelegramReceiverRecovery(DomusMindDbContext db, TelegramStreamStore streams,
    TelegramAudiencePolicy audience, TimeProvider clock)
{
    public async Task RevalidateAsync(long botId, Guid owner, long epoch, CancellationToken ct)
    {
        var pending = await db.Set<TelegramPairingRecord>().AsNoTracking()
            .Where(x => x.BotId == botId && x.State == "RecoveryPending"
                && x.Reason == "receiver_revalidating" && x.EvidenceEpoch == epoch - 1).ToListAsync(ct);
        foreach (var pairing in pending)
        {
            var before = await db.Set<TelegramStreamRecord>().AsNoTracking().SingleAsync(x => x.BotId == botId, ct);
            if (!streams.Owns(before, owner, epoch) || !before.IsContinuous) return;
            string? reason = "receiver_restarted";
            long evidence = 0;
            if (before.TimeFloorUtc >= clock.GetUtcNow().UtcDateTime.AddSeconds(-120))
            {
                Guid[] roster;
                try { roster = JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson) ?? []; }
                catch (JsonException) { roster = []; }
                (reason, evidence) = await audience.EvaluateAsync(pairing, roster, ct);
                if (reason == "authority_changed") continue;
            }
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var current = await streams.LockAsync(botId, ct);
            if (!streams.Owns(current, owner, epoch) || !current.IsContinuous) return;
            if (current.TimeFloorUtc < clock.GetUtcNow().UtcDateTime.AddSeconds(-120)) reason = "receiver_restarted";
            var recovered = reason is null && evidence == epoch;
            var changed = await db.Set<TelegramPairingRecord>().Where(x => x.Id == pairing.Id
                && x.State == "RecoveryPending" && x.Revision == pairing.Revision && x.Generation == pairing.Generation)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, recovered ? "Verified" : "Paused")
                    .SetProperty(x => x.Reason, recovered ? null : reason ?? "stream_changed")
                    .SetProperty(x => x.EvidenceEpoch, recovered ? epoch : pairing.EvidenceEpoch)
                    .SetProperty(x => x.Generation, recovered ? pairing.Generation : pairing.Generation + 1)
                    .SetProperty(x => x.Revision, pairing.Revision + 1), ct);
            if (changed == 1 && recovered)
            {
                db.Set<TelegramSecurityAuditRecord>().Add(new() { Id = Guid.NewGuid(), PairingId = pairing.Id,
                    ActorUserId = pairing.ManagerUserId, Action = "receiver_audience_revalidated", AtUtc = clock.GetUtcNow().UtcDateTime });
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
        }
    }
}
