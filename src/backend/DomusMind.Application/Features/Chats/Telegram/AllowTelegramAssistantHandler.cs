using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;

namespace DomusMind.Application.Features.Chats.Telegram;

/// <summary>
/// Changes whether the assistant interprets what the verified group writes, within the current household read consent. It has no
/// expiry of its own: it ends when a manager withdraws it, or with the consent (BR-TELEGRAM-JOB-POLICY).
/// </summary>
public sealed class AllowTelegramAssistantHandler(IDomusMindDbContext db, TelegramAccess access, TelegramSharedAgenda agenda,
    TelegramAudiencePolicy audience, TelegramReadDisclosurePolicy disclosures, TimeProvider clock)
    : ICommandHandler<AllowTelegramAssistantCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(AllowTelegramAssistantCommand command, CancellationToken ct)
    {
        await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
        var request = command.Request;
        var pairing = await agenda.PairingAsync(command.FamilyId, ct) ?? throw new TelegramOperationException("audience_unverified");
        var grant = await agenda.GrantAsync(pairing.Id, ct) ?? throw new TelegramOperationException("consent_review_required");
        if (grant.Id != request.GrantId || grant.Revision != request.ExpectedGrantRevision)
            throw new TelegramOperationException("configuration_changed");
        if (grant.AllowInference == request.Allow) return Result(grant);

        if (request.Allow) await RequireCurrentConsentAsync(command, pairing, grant, ct);

        // The schedule keeps its authority: it never uses the assistant, so this does not change what it may read or send.
        var previous = grant.Revision;
        grant.AllowInference = request.Allow;
        grant.Revision++;
        if (await agenda.JobAsync(pairing.Id, ct) is { } job && job.GrantId == grant.Id && job.GrantRevision == previous)
            job.GrantRevision = grant.Revision;

        db.Set<TelegramSecurityAuditRecord>().Add(new()
        {
            Id = Guid.NewGuid(), PairingId = pairing.Id, GrantId = grant.Id, ActorUserId = command.UserId,
            Action = request.Allow ? "assistant_allowed" : "assistant_withdrawn", AtUtc = clock.GetUtcNow().UtcDateTime,
        });
        await TelegramAccess.SaveAsync(db, ct);
        return Result(grant);
    }

    private async Task RequireCurrentConsentAsync(AllowTelegramAssistantCommand command, TelegramPairingRecord pairing,
        TelegramReadGrantRecord grant, CancellationToken ct)
    {
        var disclosure = await disclosures.ReadAsync(command.FamilyId, ct);
        if (disclosure.Model.Revision != command.Request.DisclosureRevision || disclosure.Route.Targets.Count == 0)
            throw new TelegramOperationException("disclosures_changed");

        var zone = await agenda.TimeZoneAsync(command.FamilyId, ct);
        if (!TelegramSharedAgenda.ConsentMatches(grant, pairing, zone, disclosure.Model.Revision))
            throw new TelegramOperationException("consent_review_required");
        if (!await audience.IsSafeAsync(pairing.Id, ct)) throw new TelegramOperationException("audience_unverified");
    }

    private static TelegramMutationResult Result(TelegramReadGrantRecord grant) =>
        new(grant.Id, grant.AllowInference ? "Allowed" : "Withdrawn");
}
