using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramPublicationConfiguration(IDomusMindDbContext db, ITelegramTransientBodies bodies, TimeProvider clock)
{
    public static void Enable(TelegramPublicationJobRecord job, Guid actor, DateTime now, TimeZoneInfo zone,
        long pairingGeneration, long grantRevision, string disclosureRevision)
    {
        var yesterday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, zone)).AddDays(-1);
        if (job.LocalDateFence is null || job.LocalDateFence < yesterday) job.LocalDateFence = yesterday;
        job.State = "Enabled"; job.Reason = null; job.Revision++; job.EnabledRevision = job.Revision;
        job.AuthorizedByUserId = actor; job.EnabledAtUtc = now; job.LastScanAtUtc = now;
        job.PairingGeneration = pairingGeneration; job.GrantRevision = grantRevision;
        job.DisclosedRouteRevision = disclosureRevision;
    }

    public static void Pause(TelegramPublicationJobRecord job, string reason)
    {
        job.State = "Paused"; job.Reason = reason; job.Revision++; job.EnabledRevision = null;
    }

    public async Task SaveAsync(TelegramPublicationJobRecord job, Guid actor, string action, CancellationToken ct,
        ITelegramAgendaSettingsTransaction? transaction = null)
    {
        // Configuration invalidation closes durable old work in the same save; it never recalls an external send.
        var pending = await db.Set<TelegramExecutionRecord>().Where(x => x.JobId == job.Id
            && x.State != "Confirmed" && x.State != "Failed" && x.State != "Skipped" && x.State != "Uncertain" && x.State != "Cancelled").ToListAsync(ct);
        var ids = pending.Select(x => x.Id).ToArray();
        foreach (var row in pending)
        {
            row.State = row.State == "Sending" ? "Uncertain" : "Cancelled"; row.Reason = "job_configuration_changed";
            row.InputCiphertext = row.ResultCiphertext = null; row.ClaimId = null; row.ClaimExpiresAtUtc = null; row.Revision++;
        }
        foreach (var part in await db.Set<TelegramDeliveryPartRecord>().Where(x => ids.Contains(x.ExecutionId)
            && (x.State == "Sending" || x.State == "Pending")).ToListAsync(ct))
        { part.State = part.State == "Sending" ? "Uncertain" : "Cancelled"; part.Reason = "job_configuration_changed"; part.Revision++; }
        job.ActiveExecutionId = null;
        db.Set<TelegramSecurityAuditRecord>().Add(new() { Id = Guid.NewGuid(), PairingId = job.PairingId,
            JobId = job.Id, ActorUserId = actor, Action = action, AtUtc = clock.GetUtcNow().UtcDateTime });
        await TelegramAccess.SaveAsync(db, ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        foreach (var id in ids) bodies.Forget(id);
    }
}
