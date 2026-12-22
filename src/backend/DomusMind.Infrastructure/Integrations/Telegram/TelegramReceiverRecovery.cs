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
                && (x.Reason == "receiver_revalidating" || x.Reason == "receiver_revalidating_legacy")
                && x.EvidenceEpoch <= epoch).ToListAsync(ct);
        foreach (var pairing in pending)
        {
            var before = await db.Set<TelegramStreamRecord>().AsNoTracking().SingleAsync(x => x.BotId == botId, ct);
            if (!streams.Owns(before, owner, epoch) || !before.IsContinuous
                || !(await streams.ReadAsync(botId, ct)).IsContinuous) return;
            Guid[] roster;
            try { roster = JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson) ?? []; }
            catch (JsonException) { roster = []; }
            var (reason, evidence) = await audience.EvaluateAsync(pairing, roster, ct);
            // Infrastructure may recover later. Keep the existing authority dormant meanwhile.
            if (reason is "authority_changed" or "transport_unavailable" or "stream_unverified" or "stream_changed") continue;
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var current = await streams.LockAsync(botId, ct);
            if (!streams.Owns(current, owner, epoch) || !current.IsContinuous
                || current.LastPollAtUtc < clock.GetUtcNow().UtcDateTime.AddSeconds(-60)) return;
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
                if (pairing.Reason == "receiver_revalidating_legacy")
                    await RecoverLegacyAuthorityAsync(pairing, ct);
                db.Set<TelegramSecurityAuditRecord>().Add(new() { Id = Guid.NewGuid(), PairingId = pairing.Id,
                    ActorUserId = pairing.ManagerUserId, Action = "receiver_audience_revalidated", AtUtc = clock.GetUtcNow().UtcDateTime });
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
        }
    }

    private async Task RecoverLegacyAuthorityAsync(TelegramPairingRecord pairing, CancellationToken ct)
    {
        // The old receiver invalidated one generation for this technical pause.
        // Rebind only that immediately preceding authority; never rewind a generation,
        // grant new scopes, revive a revoked grant or resume a manager-paused job.
        var old = pairing.Generation - 1;
        await db.Set<TelegramPairingRecord>().Where(x => x.Id == pairing.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.ShoppingConsentGeneration,
                    x => x.ShoppingConsentGeneration == old ? pairing.Generation : x.ShoppingConsentGeneration)
                .SetProperty(x => x.FamilyActionConsentGeneration,
                    x => x.FamilyActionConsentGeneration == old ? pairing.Generation : x.FamilyActionConsentGeneration)
                .SetProperty(x => x.DocumentAnswerConsentGeneration,
                    x => x.DocumentAnswerConsentGeneration == old ? pairing.Generation : x.DocumentAnswerConsentGeneration), ct);
        var now = clock.GetUtcNow().UtcDateTime;
        await db.Set<TelegramReadGrantRecord>().Where(x => x.PairingId == pairing.Id && x.FamilyId == pairing.FamilyId
                && x.PairingGeneration == old && x.RevokedAtUtc == null
                && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.PairingGeneration, pairing.Generation), ct);
        await db.Set<TelegramPublicationJobRecord>().Where(x => x.PairingId == pairing.Id && x.FamilyId == pairing.FamilyId
                && x.State == "Paused" && x.Reason == "audience_unverified" && x.PairingGeneration == old
                && x.EnabledAtUtc != null && x.AuthorizedByUserId != null && x.RevokedAtUtc == null
                && db.Set<TelegramReadGrantRecord>().Any(g => g.Id == x.GrantId && g.PairingId == pairing.Id
                    && g.PairingGeneration == pairing.Generation && g.Revision == x.GrantRevision
                    && g.RevokedAtUtc == null && (g.ExpiresAtUtc == null || g.ExpiresAtUtc > now)))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Enabled").SetProperty(x => x.Reason, (string?)null)
                .SetProperty(x => x.PairingGeneration, pairing.Generation)
                .SetProperty(x => x.Revision, x => x.Revision + 1)
                .SetProperty(x => x.EnabledRevision, x => x.Revision + 1)
                .SetProperty(x => x.ActiveExecutionId, (Guid?)null), ct);
    }
}
