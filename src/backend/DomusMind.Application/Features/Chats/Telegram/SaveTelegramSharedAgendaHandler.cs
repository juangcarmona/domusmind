using System.Globalization;
using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

/// <summary>Starts, changes or stops the daily summary. It needs the current decision that lets the bot help in the group.</summary>
public sealed class SaveTelegramSharedAgendaHandler(IDomusMindDbContext db, TelegramAccess access,
    TelegramSharedAgenda agenda, TelegramAudiencePolicy audience, TelegramReadDisclosurePolicy disclosures,
    TelegramPublicationConfiguration configuration, TelegramAgendaOccurrences occurrences,
    ITelegramAgendaSettingsFence settingsFence, TimeProvider clock)
    : ICommandHandler<SaveTelegramSharedAgendaCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(SaveTelegramSharedAgendaCommand command, CancellationToken ct)
    {
        var (familyId, userId, request) = command;
        await access.RequireManagerAsync(familyId, userId, ct);
        var pairing = await agenda.PairingAsync(familyId, ct);
        if (pairing is null || pairing.Id != request.PairingId || pairing.Generation != request.PairingGeneration)
            throw new TelegramOperationException("audience_unverified");
        if (!TimeOnly.TryParseExact(request.AtLocal, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var at))
            throw new TelegramOperationException("publication_configuration_invalid");

        // Stopping is always safe, so it does not ask Telegram who is in the group.
        if (!request.Publish) return await StopAsync(pairing, userId, request, ct);

        var timezone = await agenda.TimeZoneAsync(familyId, ct);
        if (timezone is null || !TelegramPublicationTiming.TryZone(timezone, out var zone))
            throw new TelegramOperationException("household_time_zone_required");
        if (request.ExpectedTimeZone is not null && request.ExpectedTimeZone != timezone)
            throw new TelegramOperationException("household_time_zone_changed");
        if (TelegramPublicationTiming.IsQuiet(at, TelegramSharedAgenda.QuietStart, TelegramSharedAgenda.QuietEnd))
            throw new TelegramOperationException("quiet_hours");

        var roster = await RequireCurrentAudienceAsync(pairing, ct);
        var consent = await agenda.GrantAsync(pairing.Id, ct);
        await using var fence = await settingsFence.BeginAsync(pairing,
            [userId, pairing.ManagerUserId, consent?.AuthorizerUserId ?? userId], roster, ct);
        pairing = await RequireUnchangedAsync(pairing, userId, timezone, roster, ct);

        var disclosure = await disclosures.ReadAsync(ct);
        if (disclosure.Revision != request.DisclosureRevision) throw new TelegramOperationException("disclosures_changed");
        var grant = await agenda.GrantAsync(pairing.Id, ct);
        if (grant is null || !await agenda.IsCurrentAsync(grant, pairing, timezone, disclosure, ct))
            throw new TelegramOperationException("consent_review_required");

        var job = await agenda.JobAsync(pairing.Id, ct);
        if (job is { State: "Enabled" } && job.TimeZoneId == timezone && job.AtLocal == at && job.GrantId == grant.Id && job.GrantRevision == grant.Revision)
            return new(job.Id, job.State, job.Reason);
        if (grant.Revision != request.ExpectedGrantRevision || job?.Revision != request.ExpectedJobRevision)
            throw new TelegramOperationException("configuration_changed");

        job ??= Create(pairing, userId, timezone);
        var covered = await occurrences.InspectAsync(job, timezone, ct);
        if (covered.Block is { } block) throw new TelegramOperationException(block);

        job.LocalDateFence = covered.Fence;
        job.TimeZoneId = timezone;
        job.GrantId = grant.Id;
        job.AtLocal = at;
        // Every change of this group's settings contends on the pairing revision.
        db.Set<TelegramPairingRecord>().Attach(pairing);
        pairing.Revision++;
        TelegramPublicationConfiguration.Enable(job, userId, clock.GetUtcNow().UtcDateTime, zone!, pairing.Generation,
            grant.Revision, grant.DisclosedRouteRevision);
        await configuration.SaveAsync(job, userId, "shared_agenda_configured", ct, fence);
        return new(job.Id, job.State, job.Reason);
    }

    private async Task<TelegramMutationResult> StopAsync(TelegramPairingRecord pairing, Guid userId, SaveTelegramSharedAgendaRequest request, CancellationToken ct)
    {
        var job = await agenda.JobAsync(pairing.Id, ct) ?? throw new TelegramOperationException("configuration_changed");
        if (job.State == "Paused") return new(job.Id, job.State, job.Reason);
        if (job.Revision != request.ExpectedJobRevision) throw new TelegramOperationException("configuration_changed");
        TelegramPublicationConfiguration.Pause(job, "manager_paused");
        await configuration.SaveAsync(job, userId, "job_paused", ct);
        return new(job.Id, job.State, job.Reason);
    }

    private TelegramPublicationJobRecord Create(TelegramPairingRecord pairing, Guid userId, string timezone)
    {
        var job = new TelegramPublicationJobRecord
        {
            Id = Guid.NewGuid(), PairingId = pairing.Id, FamilyId = pairing.FamilyId,
            Name = "Agenda compartida", CreatedAtUtc = clock.GetUtcNow().UtcDateTime, CreatedByUserId = userId,
            TimeZoneId = timezone,
            QuietStart = TelegramSharedAgenda.QuietStart, QuietEnd = TelegramSharedAgenda.QuietEnd,
        };
        db.Set<TelegramPublicationJobRecord>().Add(job);
        return job;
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

    private async Task<TelegramPairingRecord> RequireUnchangedAsync(TelegramPairingRecord pairing, Guid userId, string timezone, Guid[] roster, CancellationToken ct)
    {
        var latest = await agenda.PairingAsync(pairing.FamilyId, ct);
        if (latest is null || latest.Id != pairing.Id || latest.Generation != pairing.Generation
            || latest.EvidenceEpoch != pairing.EvidenceEpoch || latest.Revision != pairing.Revision
            || latest.State != "Verified" || await agenda.TimeZoneAsync(pairing.FamilyId, ct) != timezone)
            throw new TelegramOperationException("configuration_changed");
        await access.RequireManagerAsync(latest.FamilyId, userId, ct);
        await access.RequireManagerAsync(latest.FamilyId, latest.ManagerUserId, ct);
        await RequireLocalRosterAsync(latest, roster, ct);
        return latest;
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
