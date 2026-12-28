using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.BackgroundJobs.Telegram;

public static class TelegramExecutionRetention
{
    private static readonly string[] Terminal = TelegramExecutionFinalizer.Terminal;
    public static async Task RecoverAsync(DomusMindDbContext db, ITelegramTransientBodies bodies,
        long botId, long epoch, CancellationToken ct)
    {
        var interrupted = await db.Set<TelegramExecutionRecord>().Where(x => x.BotId == botId
            && x.StreamEpoch != epoch && !Terminal.Contains(x.State)).ToListAsync(ct);
        var interruptedIds = interrupted.Select(x => x.Id).ToArray();
        var partial = (await db.Set<TelegramDeliveryPartRecord>().AsNoTracking().Where(x => interruptedIds.Contains(x.ExecutionId)
            && x.State == "Confirmed").Select(x => x.ExecutionId).Distinct().ToListAsync(ct)).ToHashSet();
        foreach (var row in interrupted)
        {
            row.State = row.State == "Sending" ? "Uncertain" : "Failed";
            row.Reason = partial.Contains(row.Id) ? row.State == "Uncertain" ? "partial_uncertain" : "partial_failed" : "process_restarted";
            row.InputCiphertext = row.ResultCiphertext = null; row.ClaimId = null; row.ClaimExpiresAtUtc = null;
            row.Revision++; bodies.Forget(row.Id);
        }
        await ClosePartsAsync(db, interrupted.Select(x => x.Id).ToArray(), "process_restarted", ct);
        await db.SaveChangesAsync(ct);
    }
    public static async Task PurgeAsync(DomusMindDbContext db, ITelegramTransientBodies bodies,
        DateTime now, CancellationToken ct)
    {
        var interrupted = await db.Set<TelegramExecutionRecord>().AsNoTracking().Where(x =>
            (x.State == "Producing" || x.State == "Sending") && x.ClaimExpiresAtUtc <= now).Select(x => x.Id).Take(100).ToListAsync(ct);
        foreach (var id in interrupted)
            await new TelegramExecutionFinalizer(db, bodies).CloseAsync(id, "Failed", "processing_interrupted", ct);
        var expiring = await db.Set<TelegramExecutionRecord>().Where(x => (x.InputCiphertext != null
                || x.ResultCiphertext != null || !Terminal.Contains(x.State))
            && (x.BodyExpiresAtUtc <= now || Terminal.Contains(x.State))).ToListAsync(ct);
        var expiringIds = expiring.Select(x => x.Id).ToArray();
        var partial = (await db.Set<TelegramDeliveryPartRecord>().AsNoTracking().Where(x => expiringIds.Contains(x.ExecutionId)
            && x.State == "Confirmed").Select(x => x.ExecutionId).Distinct().ToListAsync(ct)).ToHashSet();
        foreach (var row in expiring)
        {
            if (!Terminal.Contains(row.State))
            {
                row.State = row.State == "Sending" ? "Uncertain" : partial.Contains(row.Id) ? "Skipped" : "Failed";
                row.Reason = partial.Contains(row.Id) ? row.State == "Uncertain" ? "partial_uncertain" : "partial_policy" : "payload_expired";
            }
            row.InputCiphertext = row.ResultCiphertext = null; row.ClaimId = null; row.ClaimExpiresAtUtc = null;
            bodies.Forget(row.Id); row.Revision++;
        }
        await ClosePartsAsync(db, expiring.Select(x => x.Id).ToArray(), "payload_expired", ct);
        await db.SaveChangesAsync(ct);
        var expiredIds = db.Set<TelegramExecutionRecord>().Where(x => x.ReceivedAtUtc <= now.AddDays(-30)).Select(x => x.Id);
        await db.Set<TelegramPublicationJobRecord>().Where(x => x.LastExecutionId != null && expiredIds.Contains(x.LastExecutionId.Value))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastExecutionId, (Guid?)null), ct);
        await db.Set<TelegramPublicationJobRecord>().Where(x => x.ActiveExecutionId != null &&
            db.Set<TelegramExecutionRecord>().Any(e => e.Id == x.ActiveExecutionId && Terminal.Contains(e.State)))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ActiveExecutionId, (Guid?)null), ct);
        await db.Set<TelegramExecutionRecord>().Where(x => x.ReceivedAtUtc <= now.AddDays(-30)).ExecuteDeleteAsync(ct);
        await db.Set<TelegramReadGrantRecord>().Where(x => x.RevokedAtUtc == null && x.ExpiresAtUtc <= now)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAtUtc, x => x.ExpiresAtUtc)
                .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
        var cutoff = now.AddDays(-90);
        await db.Set<TelegramSecurityAuditRecord>().Where(a => db.Set<TelegramReadGrantRecord>()
            .Any(g => g.Id == a.GrantId && g.RevokedAtUtc <= cutoff)).ExecuteDeleteAsync(ct);
        await db.Set<TelegramReadGrantRecord>().Where(x => x.RevokedAtUtc <= cutoff).ExecuteDeleteAsync(ct);
        await db.Set<TelegramSecurityAuditRecord>().Where(a => db.Set<TelegramPublicationJobRecord>()
            .Any(j => j.Id == a.JobId && j.RevokedAtUtc <= cutoff)).ExecuteDeleteAsync(ct);
        await db.Set<TelegramPublicationJobRecord>().Where(x => x.RevokedAtUtc <= cutoff).ExecuteDeleteAsync(ct);
        await db.Set<TelegramShoppingProposal>().Where(x => x.Ciphertext != null && x.ExpiresAtUtc <= now)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.Ciphertext, (byte[]?)null), ct);
        await db.Set<TelegramShoppingProposal>().Where(x => x.ExpiresAtUtc <= now.AddDays(-30)).ExecuteDeleteAsync(ct);
        if (bodies is TelegramTransientBodies memory) memory.SweepExpired();
    }
    private static async Task ClosePartsAsync(DomusMindDbContext db, Guid[] ids, string reason, CancellationToken ct)
    {
        await db.Set<TelegramDeliveryPartRecord>().Where(x => ids.Contains(x.ExecutionId) && x.State == "Sending")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Uncertain").SetProperty(x => x.Reason, reason)
                .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
        await db.Set<TelegramDeliveryPartRecord>().Where(x => ids.Contains(x.ExecutionId) && x.State == "Pending")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Cancelled").SetProperty(x => x.Reason, reason)
                .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
    }
}
