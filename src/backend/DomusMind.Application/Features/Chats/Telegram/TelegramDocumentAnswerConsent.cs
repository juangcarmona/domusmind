using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

internal static class TelegramDocumentAnswerConsent
{
    internal const int CurrentDisclosureRevision = 1;

    internal static long CurrentRevision(TelegramPairingRecord pairing) =>
        pairing.State == "Verified" && pairing.DocumentAnswerAuthorizerUserId.HasValue
            && pairing.DocumentAnswerConsentGeneration == pairing.Generation ? pairing.DocumentAnswerConsentRevision : 0;

    internal static bool AllowsFamilyPdfIntake(TelegramPairingRecord pairing) =>
        CurrentRevision(pairing) > 0 && pairing.DocumentAnswerDisclosureRevision == CurrentDisclosureRevision;

    internal static bool IsDefiniteAudienceChange(string? reason) =>
        reason is "audience_changed" or "membership_changed" or "identity_changed" or "roster_invalid" or "destination_changed";

    internal static async Task RevokeForAudienceChangeAsync(IDomusMindDbContext db, TelegramPairingRecord pairing,
        string? reason, CancellationToken ct)
    {
        if (CurrentRevision(pairing) <= 0 || !IsDefiniteAudienceChange(reason))
            return;

        // A confirmed change requires fresh consent even if the group later returns to its former roster.
        await db.Set<TelegramPairingRecord>().Where(item => item.Id == pairing.Id && item.State == "Verified"
            && item.Generation == pairing.Generation && item.DocumentAnswerConsentRevision == pairing.DocumentAnswerConsentRevision)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.DocumentAnswerAuthorizerUserId, (Guid?)null)
                .SetProperty(item => item.DocumentAnswerConsentGeneration, (long?)null)
                .SetProperty(item => item.DocumentAnswerDisclosureRevision, 0)
                .SetProperty(item => item.DocumentAnswerConsentRevision, item => item.DocumentAnswerConsentRevision + 1)
                .SetProperty(item => item.Revision, item => item.Revision + 1), ct);
    }
}

public sealed record SetTelegramDocumentAnswerConsentCommand(Guid FamilyId, Guid UserId, TelegramDocumentAnswerConsentRequest Request)
    : ICommand<TelegramMutationResult>;

public sealed class SetTelegramDocumentAnswerConsentHandler(IDomusMindDbContext db, TelegramAccess access,
    TelegramAudiencePolicy audience, TimeProvider clock, TelegramGroupDocumentAnswers? documents = null)
    : ICommandHandler<SetTelegramDocumentAnswerConsentCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(SetTelegramDocumentAnswerConsentCommand command, CancellationToken ct)
    {
        await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
        var request = command.Request;
        var pairing = await db.Set<TelegramPairingRecord>().SingleOrDefaultAsync(x =>
            x.FamilyId == command.FamilyId && x.Id == request.PairingId && x.State != "Revoked", ct)
            ?? throw new TelegramOperationException("pairing_not_found");
        if (pairing.Generation != request.PairingGeneration || pairing.DocumentAnswerConsentRevision != request.ExpectedRevision)
            throw new TelegramOperationException("concurrent_or_conflicting_change");
        if (request.Enabled)
        {
            if (request.DisclosureRevision != TelegramDocumentAnswerConsent.CurrentDisclosureRevision)
                throw new TelegramOperationException("document_answer_disclosure_changed");
            if (documents?.Available != true) throw new TelegramOperationException("document_answers_unavailable");
            if (pairing.State != "Verified" || !await HasCurrentAudienceAsync(pairing, ct))
                throw new TelegramOperationException("audience_unverified");
        }

        await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
        pairing.DocumentAnswerAuthorizerUserId = request.Enabled ? command.UserId : null;
        pairing.DocumentAnswerConsentGeneration = request.Enabled ? pairing.Generation : null;
        pairing.DocumentAnswerDisclosureRevision = request.Enabled ? TelegramDocumentAnswerConsent.CurrentDisclosureRevision : 0;
        pairing.DocumentAnswerConsentRevision++;
        pairing.Revision++;
        TelegramAccess.Audit(db, pairing.Id, command.UserId,
            request.Enabled ? "document_answers_enabled" : "document_answers_revoked", clock.GetUtcNow().UtcDateTime);
        await TelegramAccess.SaveAsync(db, ct);
        return new(pairing.Id, request.Enabled ? "Enabled" : "Revoked");
    }

    private async Task<bool> HasCurrentAudienceAsync(TelegramPairingRecord pairing, CancellationToken ct)
    {
        Guid[]? roster;
        try { roster = JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson); }
        catch (JsonException) { return false; }
        if (roster is null || pairing.AttestedAtUtc is null) return false;
        var (reason, epoch) = await audience.EvaluateAsync(pairing, roster, ct);
        return reason is null && epoch == pairing.EvidenceEpoch;
    }
}
