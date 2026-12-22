using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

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
            if (documents?.Available != true) throw new TelegramOperationException("document_answers_unavailable");
            if (pairing.State != "Verified" || !await HasCurrentAudienceAsync(pairing, ct))
                throw new TelegramOperationException("audience_unverified");
        }

        await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
        pairing.DocumentAnswerAuthorizerUserId = request.Enabled ? command.UserId : null;
        pairing.DocumentAnswerConsentGeneration = request.Enabled ? pairing.Generation : null;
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
