using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramPublicationPolicy(IDomusMindDbContext db, TelegramReadAuthority reads,
    TelegramAccess access, TelegramReadDisclosurePolicy disclosures, TelegramSharedAgenda agenda, TimeProvider clock)
{
    public const string QuietHoursStarted = "quiet_hours";

    private static TelegramReadScope? Scope(TelegramPublicationJobRecord job, TelegramReadScope grant) =>
        grant.Allows("Agenda") && TelegramPublicationTiming.TryZone(job.TimeZoneId, out var zone) ? new(["Agenda"], zone!) : null;

    public async Task<string?> InvalidationReasonAsync(TelegramPublicationJobRecord job, CancellationToken ct)
    {
        if (job.State != "Enabled") return null;
        if (job.AuthorizedByUserId is null || job.EnabledRevision != job.Revision) return "job_authority_changed";
        try { await access.RequireManagerAsync(job.FamilyId, job.AuthorizedByUserId.Value, ct); }
        catch (UnauthorizedAccessException) { return "authorization_revoked"; }
        var grant = await db.Set<TelegramReadGrantRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == job.GrantId, ct);
        if (grant is null || grant.RevokedAtUtc is not null || grant.Revision != job.GrantRevision) return "grant_unavailable";
        try { await access.RequireManagerAsync(job.FamilyId, grant.AuthorizerUserId, ct); }
        catch (UnauthorizedAccessException) { return "authorization_revoked"; }
        if (!await db.Set<TelegramPairingRecord>().AnyAsync(x => x.Id == job.PairingId && (x.State == "Verified" || x.State == "RecoveryPending"
                && (x.Reason == "receiver_revalidating" || x.Reason == "receiver_revalidating_legacy"))
            && x.Generation == job.PairingGeneration, ct)) return "audience_unverified";
        var disclosure = await disclosures.ReadAsync(ct);
        return disclosure.Revision != job.DisclosedRouteRevision || disclosure.InboxCaptureUrl is null
            ? "disclosures_changed" : null;
    }
    public async Task<AuthorizedTelegramRead?> AuthorizeAsync(TelegramPublicationJobRecord job, CancellationToken ct)
    {
        if (job.State != "Enabled" || job.EnabledRevision != job.Revision || job.AuthorizedByUserId is null) return null;
        try { await access.RequireManagerAsync(job.FamilyId, job.AuthorizedByUserId.Value, ct); }
        catch (UnauthorizedAccessException) { return null; }
        var read = await reads.AuthorizeAsync(job.GrantId, null, ct);
        if (read is null || read.Pairing.Id != job.PairingId || read.Pairing.FamilyId != job.FamilyId
            || read.Pairing.Generation != job.PairingGeneration || read.Grant.Revision != job.GrantRevision
            || read.Grant.DisclosedRouteRevision != job.DisclosedRouteRevision) return null;
        var scope = Scope(job, read.Scope);
        return scope is null ? null : read with { Scope = scope };
    }
    public async Task<bool> IsCurrentAsync(TelegramExecutionRecord execution, CancellationToken ct)
    {
        var job = await db.Set<TelegramPublicationJobRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == execution.JobId
            && x.FamilyId == execution.FamilyId && x.PairingId == execution.PairingId && x.GrantId == execution.GrantId
            && x.State == "Enabled" && x.Revision == execution.JobRevision && x.EnabledRevision == execution.JobRevision, ct);
        if (job?.AuthorizedByUserId is null || job.PairingGeneration != execution.PairingGeneration
            || job.GrantRevision != execution.GrantRevision) return false;
        try { await access.RequireManagerAsync(job.FamilyId, job.AuthorizedByUserId.Value, ct); return true; }
        catch (UnauthorizedAccessException) { return false; }
    }
    public async Task<string?> DeliveryReasonAsync(TelegramExecutionRecord execution, CancellationToken ct)
    {
        if (execution.JobId is null) return null;
        var job = await db.Set<TelegramPublicationJobRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == execution.JobId, ct);
        if (job is null || !TelegramPublicationTiming.TryZone(job.TimeZoneId, out var zone)) return "job_unavailable";
        var local = LocalTime.At(clock.GetUtcNow().UtcDateTime, zone!);
        return (await agenda.QuietHoursAsync(job.FamilyId, ct)).Contains(TimeOnly.FromDateTime(local)) ? QuietHoursStarted : null;
    }
}
