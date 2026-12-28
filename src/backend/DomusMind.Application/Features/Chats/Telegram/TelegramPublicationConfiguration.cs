using System.Globalization;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramPublicationConfiguration(IDomusMindDbContext db, TelegramAccess access,
    TelegramReadAuthority reads, TelegramReadResources resources, ITelegramTransientBodies bodies, TimeProvider clock)
{
    public async Task<TelegramPublicationJobRecord> FromRequestAsync(Guid family, Guid user,
        TelegramPublicationRequest request, CancellationToken ct)
    {
        await access.RequireManagerAsync(family, user, ct);
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 80 || request.ResourceIds is null
            || request.ResourceIds.Count > 100 || request.ResourceIds.Any(x => x == Guid.Empty)
            || request.AllSharedResources && request.ResourceIds.Count != 0
            || !TimeOnly.TryParseExact(request.AtLocal, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var at)
            || !TimeOnly.TryParseExact(request.QuietStart, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var quietStart)
            || !TimeOnly.TryParseExact(request.QuietEnd, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var quietEnd)
            || quietStart == quietEnd || !TelegramPublicationTiming.TryZone(request.TimeZone, out _))
            throw new TelegramOperationException("publication_configuration_invalid");
        var read = await reads.AuthorizeAsync(request.GrantId, null, ct);
        if (read is null || read.Grant.ExpiresAtUtc is null || read.Pairing.FamilyId != family) throw new TelegramOperationException("grant_unavailable");
        var job = new TelegramPublicationJobRecord { Id = Guid.NewGuid(), FamilyId = family,
            PairingId = read.Pairing.Id, GrantId = read.Grant.Id, CreatedByUserId = user, Name = request.Name.Trim(),
            ResourceIdsJson = JsonSerializer.Serialize(request.AllSharedResources ? ["*"] : request.ResourceIds.Order().Select(x => x.ToString()).ToArray()),
            TimeZoneId = request.TimeZone, AtLocal = at, QuietStart = quietStart, QuietEnd = quietEnd,
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime };
        var scope = TelegramPublicationPolicy.Scope(job, read.Scope);
        if (scope is null || !await resources.IsValidAsync(family, scope, ct)) throw new TelegramOperationException("read_scope_denied");
        return job;
    }
    public async Task<TelegramPublicationJobRecord> LoadAsync(Guid family, Guid user, Guid id, long revision, CancellationToken ct)
    {
        await access.RequireManagerAsync(family, user, ct);
        var job = await db.Set<TelegramPublicationJobRecord>().SingleOrDefaultAsync(x => x.Id == id && x.FamilyId == family, ct)
            ?? throw new TelegramOperationException("publication_not_found");
        if (job.State == "Revoked") throw new TelegramOperationException("publication_revoked");
        if (job.Revision != revision) throw new TelegramOperationException("configuration_changed");
        return job;
    }
    public async Task FenceEnableAsync(TelegramPairingRecord pairing, TelegramPublicationJobRecord job,
        CancellationToken ct, Guid? replacedLegacyJobId = null)
    {
        var enabled = await db.Set<TelegramPublicationJobRecord>().AsNoTracking()
            .Where(x => x.PairingId == pairing.Id && x.Id != job.Id && x.Id != replacedLegacyJobId && x.State == "Enabled"
                && (job.IsSharedAgendaSchedule || x.IsSharedAgendaSchedule))
            .OrderBy(x => x.IsSharedAgendaSchedule)
            .Select(x => (bool?)x.IsSharedAgendaSchedule).FirstOrDefaultAsync(ct);
        if (enabled is { } shared)
            throw new TelegramOperationException(job.IsSharedAgendaSchedule && shared
                ? "configuration_changed"
                : "agenda_publication_already_enabled");
        // Both configuration paths contend on the pairing revision before enabling.
        db.Set<TelegramPairingRecord>().Attach(pairing);
        pairing.Revision++;
    }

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
