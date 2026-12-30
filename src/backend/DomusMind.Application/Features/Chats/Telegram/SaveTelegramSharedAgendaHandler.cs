using System.Globalization;
using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class SaveTelegramSharedAgendaHandler(IDomusMindDbContext db, TelegramAccess access,
    TelegramSharedAgenda agenda, TelegramAudiencePolicy audience, TelegramReadDisclosurePolicy disclosures,
    TelegramPublicationConfiguration configuration, TelegramLegacyAgendaTransition transition,
    ITelegramAgendaSettingsFence settingsFence, TimeProvider clock)
    : ICommandHandler<SaveTelegramSharedAgendaCommand, TelegramMutationResult>,
      ICommandHandler<ReplaceTelegramAgendaPublicationCommand, TelegramMutationResult>
{
    public Task<TelegramMutationResult> Handle(SaveTelegramSharedAgendaCommand command, CancellationToken ct) =>
        SaveAsync(command.FamilyId, command.UserId, command.Request, null, ct);

    public async Task<TelegramMutationResult> Handle(ReplaceTelegramAgendaPublicationCommand command, CancellationToken ct)
    {
        var request = command.Request;
        if (!request.ConfirmReplacement || request.LegacyJobId == Guid.Empty || request.ExpectedLegacyRevision <= 0)
            throw new TelegramOperationException("legacy_agenda_confirmation_required");
        return await SaveAsync(command.FamilyId, command.UserId,
            new(request.PairingId, request.PairingGeneration, request.ExpectedGrantRevision, request.ExpectedJobRevision,
                request.DisclosureRevision, request.ConsentToSharedAgenda, true, request.AtLocal, request.ExpectedTimeZone),
            request, ct);
    }

    private async Task<TelegramMutationResult> SaveAsync(Guid familyId, Guid userId,
        SaveTelegramSharedAgendaRequest request, ReplaceTelegramAgendaPublicationRequest? replacement, CancellationToken ct)
    {
        await access.RequireManagerAsync(familyId, userId, ct);
        var pairing = await agenda.PairingAsync(familyId, ct);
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
            await configuration.SaveAsync(job, userId, "job_paused", ct);
            return new(job.Id, job.State, job.Reason);
        }

        var timezone = await agenda.TimeZoneAsync(familyId, ct);
        if (timezone is null || !TelegramPublicationTiming.TryZone(timezone, out var zone))
            throw new TelegramOperationException("household_time_zone_required");
        if (request.ExpectedTimeZone is not null && request.ExpectedTimeZone != timezone)
            throw new TelegramOperationException("household_time_zone_changed");
        if (!TimeOnly.TryParseExact(request.AtLocal, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var at))
            throw new TelegramOperationException("publication_configuration_invalid");
        var disclosure = await disclosures.ReadAsync(familyId, ct);
        if (disclosure.Model.Revision != request.DisclosureRevision || disclosure.Model.InboxCaptureUrl is null)
            throw new TelegramOperationException("disclosures_changed");
        if (request.Publish && replacement is null && (await transition.EnabledLegacyAsync(pairing.Id, ct)).Count != 0)
            throw new TelegramOperationException("agenda_publication_already_enabled");

        Guid[]? roster = null;
        if (replacement is not null || !request.Publish || request.ExpectedTimeZone is not null
            || job is not null && job.TimeZoneId != timezone)
        {
            // Settings failures must not pause an independently enabled legacy publication.
            roster = await RequireCurrentAudienceAsync(pairing, ct);
        }
        else if (!await audience.IsSafeAsync(pairing.Id, ct))
        {
            var latest = await agenda.PairingAsync(familyId, ct);
            if (latest?.State == "Verified" && latest.Id == pairing.Id && latest.Generation == pairing.Generation
                && latest.Revision != pairing.Revision)
                throw new TelegramOperationException("configuration_changed");
            throw new TelegramOperationException("audience_unverified");
        }

        await using var fence = roster is not null
            ? await settingsFence.BeginAsync(pairing, replacement?.LegacyJobId,
                [userId, pairing.ManagerUserId, grant?.AuthorizerUserId ?? userId], roster, ct)
            : null;
        TelegramPublicationJobRecord? legacy = null;
        DateOnly? legacyDate = null;
        if (fence is not null)
        {
            var latest = await agenda.PairingAsync(familyId, ct);
            if (latest is null || latest.Id != pairing.Id || latest.Generation != pairing.Generation
                || latest.EvidenceEpoch != pairing.EvidenceEpoch || latest.Revision != pairing.Revision
                || latest.State != "Verified" || await agenda.TimeZoneAsync(familyId, ct) != timezone)
                throw new TelegramOperationException("configuration_changed");

            pairing = latest;
            await access.RequireManagerAsync(familyId, userId, ct);
            await access.RequireManagerAsync(familyId, pairing.ManagerUserId, ct);
            await RequireLocalRosterAsync(pairing, roster!, ct);
            grant = await agenda.GrantAsync(pairing.Id, ct);
            job = await agenda.JobAsync(pairing.Id, ct);
            if ((await disclosures.ReadAsync(familyId, ct)).Model.Revision != request.DisclosureRevision)
                throw new TelegramOperationException("disclosures_changed");

            if (replacement is not null)
                legacy = await db.Set<TelegramPublicationJobRecord>().SingleOrDefaultAsync(x => x.Id == replacement.LegacyJobId
                    && x.FamilyId == familyId && x.PairingId == pairing.Id && !x.IsSharedAgendaSchedule, ct)
                    ?? throw new TelegramOperationException("configuration_changed");
        }

        var consentCurrent = grant is not null
            && TelegramSharedAgenda.ConsentMatches(grant, pairing, timezone, disclosure.Model.Revision);
        if (consentCurrent)
        {
            try { await access.RequireManagerAsync(familyId, grant!.AuthorizerUserId, ct); }
            catch (UnauthorizedAccessException) { consentCurrent = false; }
        }
        if (!consentCurrent && !request.ConsentToSharedAgenda)
            throw new TelegramOperationException("consent_review_required");

        var matches = consentCurrent && job is not null && (!request.Publish || job.TimeZoneId == timezone) && job.AtLocal == at
            && job.GrantId == grant!.Id && job.GrantRevision == grant.Revision
            && job.State == (request.Publish ? "Enabled" : "Paused");

        if (replacement is not null)
        {
            if (legacy!.State == "Revoked" && legacy.Reason == TelegramLegacyAgendaTransition.Replaced && matches
                && legacy.Revision - 1 == replacement.ExpectedLegacyRevision
                && job!.Revision - 1 == (request.ExpectedJobRevision ?? 1)
                && (replacement.ExpectedJobId is null || replacement.ExpectedJobId == job.Id)
                && (replacement.ExpectedGrantId is null || replacement.ExpectedGrantId == grant!.Id)
                && await db.Set<TelegramSecurityAuditRecord>().AnyAsync(x => x.PairingId == pairing.Id
                    && x.JobId == legacy.Id && x.GrantId == grant!.Id && x.Action == TelegramLegacyAgendaTransition.Replaced, ct))
                return new(job.Id, job.State, job.Reason);

            if (legacy.State != "Enabled" || legacy.Revision != replacement.ExpectedLegacyRevision
                || grant?.Id != replacement.ExpectedGrantId || job?.Id != replacement.ExpectedJobId
                || job?.State == "Enabled")
                throw new TelegramOperationException("configuration_changed");
            var candidates = await transition.EnabledLegacyAsync(pairing.Id, ct);
            if (candidates.Count != 1)
                throw new TelegramOperationException(candidates.Count > 1 ? TelegramLegacyAgendaTransition.Multiple : "configuration_changed");

            var occurrence = await transition.InspectAsync(legacy, timezone, ct);
            if (occurrence.Block is { } block) throw new TelegramOperationException(block);
            legacyDate = occurrence.Fence;
        }
        else if (matches) return new(job!.Id, job.State, job.Reason);

        if (request.Publish && TelegramPublicationTiming.IsQuiet(at, legacy?.QuietStart ?? job?.QuietStart ?? TelegramSharedAgenda.QuietStart,
            legacy?.QuietEnd ?? job?.QuietEnd ?? TelegramSharedAgenda.QuietEnd))
            throw new TelegramOperationException("quiet_hours");
        if (grant?.Revision != request.ExpectedGrantRevision || job?.Revision != request.ExpectedJobRevision)
            throw new TelegramOperationException("configuration_changed");

        var consumedDate = legacyDate;
        if (request.Publish && job is not null)
        {
            var currentOccurrence = await transition.InspectSharedScheduleAsync(job, timezone, replacement is not null, ct);
            if (currentOccurrence.Block is { } block) throw new TelegramOperationException(block);
            consumedDate = TelegramLegacyAgendaTransition.Later(consumedDate, currentOccurrence.Fence);
        }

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
            // The assistant was allowed for the earlier terms. A manager allows it again for these.
            grant.AllowInference = false;
            grant.CreatedAtUtc = now;
            grant.AuthorizerUserId = userId;
            grant.PairingGeneration = pairing.Generation;
            grant.ReadTimeZone = timezone;
            grant.DisclosedRouteRevision = disclosure.Model.Revision;
            db.Set<TelegramSecurityAuditRecord>().Add(new() { Id = Guid.NewGuid(), PairingId = pairing.Id,
                GrantId = grant.Id, ActorUserId = userId, Action = "shared_agenda_consented", AtUtc = now });
        }
        if (job is null)
        {
            job = new() { Id = Guid.NewGuid(), PairingId = pairing.Id, FamilyId = pairing.FamilyId,
                Name = "Agenda compartida", CreatedAtUtc = now, CreatedByUserId = userId,
                ResourceIdsJson = TelegramSharedAgenda.Resources, IsSharedAgendaSchedule = true, TimeZoneId = timezone,
                QuietStart = TelegramSharedAgenda.QuietStart, QuietEnd = TelegramSharedAgenda.QuietEnd };
            db.Set<TelegramPublicationJobRecord>().Add(job);
        }

        if (legacy is not null)
        {
            job.QuietStart = legacy.QuietStart;
            job.QuietEnd = legacy.QuietEnd;
            legacy.State = "Revoked";
            legacy.Reason = TelegramLegacyAgendaTransition.Replaced;
            legacy.Revision++;
            legacy.EnabledRevision = null;
            legacy.RevokedAtUtc = clock.GetUtcNow().UtcDateTime;
            db.Set<TelegramSecurityAuditRecord>().Add(new()
            {
                Id = Guid.NewGuid(), PairingId = pairing.Id, JobId = legacy.Id, GrantId = grant.Id,
                ActorUserId = userId, Action = TelegramLegacyAgendaTransition.Replaced, AtUtc = legacy.RevokedAtUtc.Value,
            });
        }

        job.GrantId = grant.Id;
        job.GrantRevision = grant.Revision;
        job.AtLocal = at;
        if (request.Publish)
        {
            job.LocalDateFence = consumedDate;
            job.TimeZoneId = timezone;
            await configuration.FenceEnableAsync(pairing, job, ct, legacy?.Id);
            TelegramPublicationConfiguration.Enable(job, userId, clock.GetUtcNow().UtcDateTime, zone!, pairing.Generation,
                grant.Revision, grant.DisclosedRouteRevision);
        }
        else TelegramPublicationConfiguration.Pause(job, "manager_paused");
        await configuration.SaveAsync(job, userId, "shared_agenda_configured", ct, fence);
        return new(job.Id, job.State, job.Reason);
    }

    private async Task<Guid[]> RequireCurrentAudienceAsync(TelegramPairingRecord pairing, CancellationToken ct)
    {
        if (pairing.State != "Verified" || pairing.AttestedAtUtc is null)
            throw new TelegramOperationException("audience_unverified");
        Guid[]? roster;
        try { roster = JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson); }
        catch (JsonException) { throw new TelegramOperationException("audience_unverified"); }
        if (roster is null) throw new TelegramOperationException("audience_unverified");
        var result = await audience.EvaluateAsync(pairing, roster, ct);
        if (result.Reason == "authority_changed") throw new TelegramOperationException("configuration_changed");
        if (result.Reason is not null || result.Epoch != pairing.EvidenceEpoch)
            throw new TelegramOperationException("audience_unverified");
        return roster;
    }

    private async Task RequireLocalRosterAsync(TelegramPairingRecord pairing, Guid[] roster, CancellationToken ct)
    {
        var members = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking().Where(x => x.PairingId == pairing.Id
            && x.FamilyId == pairing.FamilyId && x.BotId == pairing.BotId && x.RevokedAtUtc == null
            && roster.Contains(x.Id)).ToListAsync(ct);
        if (members.Count != roster.Length) throw new TelegramOperationException("audience_unverified");
        try
        {
            foreach (var binding in members)
            {
                var member = await access.RequireMemberAsync(pairing.FamilyId, binding.UserId, ct);
                if (member.PersonId != binding.PersonId)
                    throw new TelegramOperationException("audience_unverified");
            }
        }
        catch (UnauthorizedAccessException) { throw new TelegramOperationException("audience_unverified"); }
    }
}
