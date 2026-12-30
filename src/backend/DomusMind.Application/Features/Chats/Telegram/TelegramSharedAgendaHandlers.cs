using System.Globalization;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class GetTelegramSharedAgendaHandler(IDomusMindDbContext db, TelegramAccess access,
    TelegramSharedAgenda agenda, TelegramLegacyAgendaTransition transition, TelegramReadDisclosurePolicy disclosures, TimeProvider clock)
    : IQueryHandler<GetTelegramSharedAgendaQuery, TelegramSharedAgendaSettings>
{
    public async Task<TelegramSharedAgendaSettings> Handle(GetTelegramSharedAgendaQuery query, CancellationToken ct)
    {
        await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        var zone = await agenda.TimeZoneAsync(query.FamilyId, ct);
        var pairing = await agenda.PairingAsync(query.FamilyId, ct);
        if (pairing is null) return new(zone, null, null, false, "audience_unverified",
            null, null, null, false, null, null, null, null);
        var grant = await agenda.GrantAsync(pairing.Id, ct);
        var job = await agenda.JobAsync(pairing.Id, ct);
        var disclosure = await disclosures.ReadAsync(query.FamilyId, ct);
        var current = grant is not null && disclosure.Model.InboxCaptureUrl is not null
            && TelegramSharedAgenda.ConsentMatches(grant, pairing, zone, disclosure.Model.Revision);
        if (current)
        {
            try { await access.RequireManagerAsync(query.FamilyId, grant!.AuthorizerUserId, ct); }
            catch (UnauthorizedAccessException) { current = false; }
        }
        var existing = await transition.EnabledLegacyAsync(pairing.Id, ct);
        var legacy = existing.Count == 1 ? existing[0] : null;
        var occurrence = legacy is not null && zone is not null
            ? await transition.InspectAsync(legacy, zone, ct)
            : null;
        var sharedOccurrence = job is not null && zone is not null && (legacy is not null || query.PreviewAtLocal is not null)
            ? await transition.InspectSharedScheduleAsync(job, zone, legacy is not null, ct)
            : null;
        var replacementBlock = existing.Count > 1 ? TelegramLegacyAgendaTransition.Multiple
            : occurrence?.Block ?? (legacy is not null ? sharedOccurrence?.Block : null);
        var last = job?.LastExecutionId is { } id
            ? await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.JobId == job.Id, ct)
            : null;
        var publishing = current && job is { State: "Enabled" } && job.GrantId == grant!.Id
            && job.GrantRevision == grant.Revision;
        var now = clock.GetUtcNow().UtcDateTime;
        var next = publishing ? TelegramPublicationTiming.Next(job!, now) : null;
        if (query.PreviewAtLocal is { } preview)
        {
            next = null;
            if (pairing.State == "Verified" && replacementBlock is null && sharedOccurrence?.Block is null && zone is not null
                && TimeOnly.TryParseExact(preview, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            {
                next = TelegramPublicationTiming.Next(new TelegramPublicationJobRecord
                {
                    AtLocal = time,
                    TimeZoneId = zone,
                    QuietStart = legacy?.QuietStart ?? job?.QuietStart ?? TelegramSharedAgenda.QuietStart,
                    QuietEnd = legacy?.QuietEnd ?? job?.QuietEnd ?? TelegramSharedAgenda.QuietEnd,
                    LocalDateFence = TelegramLegacyAgendaTransition.Later(sharedOccurrence?.Fence, occurrence?.Fence),
                }, now);
            }
        }
        return new(zone, grant?.Id, grant?.Revision, current,
            grant is not null && !current ? "consent_review_required" : null,
            job?.Id, job?.Revision, job?.AtLocal.ToString("HH:mm", CultureInfo.InvariantCulture), publishing,
            next,
            last?.State, last?.Reason, legacy?.Name,
            legacy is null ? null : TelegramLegacyAgendaTransition.Describe(legacy, now), replacementBlock,
            current && grant!.AllowInference);
    }
}

public sealed class RevokeTelegramSharedAgendaHandler(IDomusMindDbContext db, TelegramAccess access,
    TelegramSharedAgenda agenda, TelegramPublicationConfiguration configuration, TimeProvider clock)
    : ICommandHandler<RevokeTelegramSharedAgendaCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(RevokeTelegramSharedAgendaCommand command, CancellationToken ct)
    {
        await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
        var pairing = await agenda.PairingAsync(command.FamilyId, ct);
        var grant = pairing is null ? null : await agenda.GrantAsync(pairing.Id, ct);
        if (grant is null) return new(command.Request.GrantId, "Revoked");
        if (grant.Id != command.Request.GrantId || grant.Revision != command.Request.ExpectedGrantRevision)
            throw new TelegramOperationException("configuration_changed");
        grant.RevokedAtUtc = clock.GetUtcNow().UtcDateTime;
        grant.Revision++;
        db.Set<TelegramSecurityAuditRecord>().Add(new() { Id = Guid.NewGuid(), PairingId = grant.PairingId,
            GrantId = grant.Id, ActorUserId = command.UserId, Action = "shared_agenda_revoked", AtUtc = grant.RevokedAtUtc.Value });
        var job = await agenda.JobAsync(grant.PairingId, ct);
        if (job is null) await TelegramAccess.SaveAsync(db, ct);
        else
        {
            TelegramPublicationConfiguration.Pause(job, "grant_unavailable");
            await configuration.SaveAsync(job, command.UserId, "job_paused", ct);
        }
        return new(grant.Id, "Revoked");
    }
}
