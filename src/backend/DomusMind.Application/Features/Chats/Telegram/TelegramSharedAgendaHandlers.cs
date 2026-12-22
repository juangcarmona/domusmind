using System.Globalization;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class GetTelegramSharedAgendaHandler(IDomusMindDbContext db, TelegramAccess access,
    TelegramSharedAgenda agenda, TelegramReadDisclosurePolicy disclosures, TimeProvider clock)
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
        var existingName = await db.Set<TelegramPublicationJobRecord>().AsNoTracking()
            .Where(item => item.PairingId == pairing.Id && !item.IsSharedAgendaSchedule && item.State == "Enabled")
            .OrderBy(item => item.CreatedAtUtc).Select(item => item.Name).FirstOrDefaultAsync(ct);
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
            if (pairing.State == "Verified" && existingName is null && zone is not null
                && TimeOnly.TryParseExact(preview, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            {
                next = TelegramPublicationTiming.Next(new TelegramPublicationJobRecord
                {
                    AtLocal = time,
                    TimeZoneId = zone,
                    QuietStart = job?.QuietStart ?? TelegramSharedAgenda.QuietStart,
                    QuietEnd = job?.QuietEnd ?? TelegramSharedAgenda.QuietEnd,
                    LocalDateFence = job?.LocalDateFence,
                }, now);
            }
        }
        return new(zone, grant?.Id, grant?.Revision, current,
            grant is not null && !current ? "consent_review_required" : null,
            job?.Id, job?.Revision, job?.AtLocal.ToString("HH:mm", CultureInfo.InvariantCulture), publishing,
            next,
            last?.State, last?.Reason, existingName);
    }
}

public sealed class SaveTelegramSharedAgendaHandler(IDomusMindDbContext db, TelegramAccess access,
    TelegramSharedAgenda agenda, TelegramAudiencePolicy audience, TelegramReadDisclosurePolicy disclosures,
    TelegramPublicationConfiguration configuration, TimeProvider clock)
    : ICommandHandler<SaveTelegramSharedAgendaCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(SaveTelegramSharedAgendaCommand command, CancellationToken ct)
    {
        await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
        var request = command.Request;
        var pairing = await agenda.PairingAsync(command.FamilyId, ct);
        if (pairing is null || pairing.Id != request.PairingId || pairing.Generation != request.PairingGeneration)
            throw new TelegramOperationException("audience_unverified");
        var grant = await agenda.GrantAsync(pairing.Id, ct);
        var job = await agenda.JobAsync(pairing.Id, ct);
        var now = clock.GetUtcNow().UtcDateTime;

        // Pausing an existing schedule is safe without current audience evidence.
        if (!request.Publish && !request.ConsentToSharedAgenda && job is not null
            && TimeOnly.TryParseExact(request.AtLocal, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var pauseAt)
            && pauseAt == job.AtLocal)
        {
            if (job.State == "Paused") return new(job.Id, job.State, job.Reason);
            if (job.Revision != request.ExpectedJobRevision)
                throw new TelegramOperationException("configuration_changed");
            TelegramPublicationConfiguration.Pause(job, "manager_paused");
            await configuration.SaveAsync(job, command.UserId, "job_paused", ct);
            return new(job.Id, job.State, job.Reason);
        }

        var timezone = await agenda.TimeZoneAsync(command.FamilyId, ct);
        if (timezone is null || !TelegramPublicationTiming.TryZone(timezone, out var zone))
            throw new TelegramOperationException("household_time_zone_required");
        if (!TimeOnly.TryParseExact(request.AtLocal, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var at))
            throw new TelegramOperationException("publication_configuration_invalid");
        var disclosure = await disclosures.ReadAsync(command.FamilyId, ct);
        if (disclosure.Model.Revision != request.DisclosureRevision || disclosure.Model.InboxCaptureUrl is null)
            throw new TelegramOperationException("disclosures_changed");
        var consentCurrent = grant is not null
            && TelegramSharedAgenda.ConsentMatches(grant, pairing, timezone, disclosure.Model.Revision);
        if (consentCurrent)
        {
            try { await access.RequireManagerAsync(command.FamilyId, grant!.AuthorizerUserId, ct); }
            catch (UnauthorizedAccessException) { consentCurrent = false; }
        }
        if (!consentCurrent && !request.ConsentToSharedAgenda)
            throw new TelegramOperationException("consent_review_required");
        if (request.Publish && TelegramPublicationTiming.IsQuiet(at, job?.QuietStart ?? TelegramSharedAgenda.QuietStart,
            job?.QuietEnd ?? TelegramSharedAgenda.QuietEnd))
            throw new TelegramOperationException("quiet_hours");
        if (!await audience.IsSafeAsync(pairing.Id, ct))
        {
            var latest = await agenda.PairingAsync(command.FamilyId, ct);
            if (latest?.State == "Verified" && latest.Id == pairing.Id && latest.Generation == pairing.Generation
                && latest.Revision != pairing.Revision)
                throw new TelegramOperationException("configuration_changed");
            throw new TelegramOperationException("audience_unverified");
        }
        if (consentCurrent && job is not null && job.TimeZoneId == timezone && job.AtLocal == at
            && job.GrantId == grant!.Id && job.GrantRevision == grant.Revision
            && job.State == (request.Publish ? "Enabled" : "Paused"))
            return new(job.Id, job.State, job.Reason);
        if (grant?.Revision != request.ExpectedGrantRevision || job?.Revision != request.ExpectedJobRevision)
            throw new TelegramOperationException("configuration_changed");

        if (grant is null)
        {
            grant = new() { Id = Guid.NewGuid(), PairingId = pairing.Id, FamilyId = pairing.FamilyId,
                CapabilitiesJson = TelegramSharedAgenda.Capabilities, ResourceIdsJson = TelegramSharedAgenda.Resources };
            db.Set<TelegramReadGrantRecord>().Add(grant);
        }
        else if (!consentCurrent) grant.Revision++;

        if (!consentCurrent)
        {
            grant.CapabilitiesJson = TelegramSharedAgenda.Capabilities;
            grant.CreatedAtUtc = now;
            grant.AuthorizerUserId = command.UserId;
            grant.PairingGeneration = pairing.Generation;
            grant.ReadTimeZone = timezone;
            grant.DisclosedRouteRevision = disclosure.Model.Revision;
            db.Set<TelegramSecurityAuditRecord>().Add(new() { Id = Guid.NewGuid(), PairingId = pairing.Id,
                GrantId = grant.Id, ActorUserId = command.UserId, Action = "shared_agenda_consented", AtUtc = now });
        }
        if (job is null)
        {
            job = new() { Id = Guid.NewGuid(), PairingId = pairing.Id, FamilyId = pairing.FamilyId,
                Name = "Agenda compartida", CreatedAtUtc = now, CreatedByUserId = command.UserId,
                ResourceIdsJson = TelegramSharedAgenda.Resources, IsSharedAgendaSchedule = true,
                QuietStart = TelegramSharedAgenda.QuietStart, QuietEnd = TelegramSharedAgenda.QuietEnd };
            db.Set<TelegramPublicationJobRecord>().Add(job);
        }

        job.GrantId = grant.Id;
        job.GrantRevision = grant.Revision;
        job.TimeZoneId = timezone;
        job.AtLocal = at;
        if (request.Publish)
        {
            await configuration.FenceEnableAsync(pairing, job, ct);
            TelegramPublicationConfiguration.Enable(job, command.UserId, now, zone!, pairing.Generation,
                grant.Revision, grant.DisclosedRouteRevision);
        }
        else
        {
            db.Set<TelegramPairingRecord>().Attach(pairing);
            pairing.Revision++;
            TelegramPublicationConfiguration.Pause(job, "manager_paused");
        }
        await configuration.SaveAsync(job, command.UserId, "shared_agenda_configured", ct);
        return new(job.Id, job.State, job.Reason);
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
