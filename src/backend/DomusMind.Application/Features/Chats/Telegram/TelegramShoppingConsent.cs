using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record SetTelegramShoppingConsentCommand(Guid FamilyId, Guid UserId, TelegramShoppingConsentRequest Request, bool HonorLegacyOffer = false)
    : ICommand<TelegramMutationResult>;

public sealed class SetTelegramShoppingConsentHandler(IDomusMindDbContext db, TelegramAccess access,
    TelegramAudiencePolicy audience, TimeProvider clock, ITelegramShoppingActions? shopping = null,
    TelegramFamilyActionPlanning? familyActions = null)
    : ICommandHandler<SetTelegramShoppingConsentCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(SetTelegramShoppingConsentCommand command, CancellationToken ct)
    {
        await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
        var request = command.Request;
        var pairing = await db.Set<TelegramPairingRecord>().SingleOrDefaultAsync(x =>
            x.FamilyId == command.FamilyId && x.Id == request.PairingId && x.State != "Revoked", ct)
            ?? throw new TelegramOperationException("pairing_not_found");
        if (pairing.Generation != request.PairingGeneration
            || TelegramShoppingAuthority.ConsentRevision(pairing, request.FamilyActions) != request.ExpectedRevision)
            throw new TelegramOperationException("concurrent_or_conflicting_change");
        if (request.Enabled && request.FamilyActions && request.DisclosureRevision != TelegramShoppingAuthority.CurrentFamilyActionDisclosure
            && (!command.HonorLegacyOffer || request.DisclosureRevision != TelegramShoppingAuthority.ListAndPlanDisclosure
                || TelegramShoppingAuthority.ConsentIsCurrent(pairing, familyAction: true)))
            throw new TelegramOperationException("concurrent_or_conflicting_change");
        if (request.Enabled && (shopping is null || request.FamilyActions && familyActions?.Available != true
            || pairing.State != "Verified" || !await HasCurrentAudienceAsync(pairing, ct)))
            throw new TelegramOperationException("audience_unverified");
        await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
        if (request.FamilyActions)
        {
            pairing.FamilyActionAuthorizerUserId = request.Enabled ? command.UserId : null;
            pairing.FamilyActionConsentGeneration = request.Enabled ? pairing.Generation : null;
            pairing.FamilyActionConsentRevision++;
            pairing.FamilyActionDisclosureRevision = request.Enabled ? request.DisclosureRevision!.Value : 0;
        }
        else
        {
            pairing.ShoppingAuthorizerUserId = request.Enabled ? command.UserId : null;
            pairing.ShoppingConsentGeneration = request.Enabled ? pairing.Generation : null;
            pairing.ShoppingConsentRevision++;
        }
        pairing.Revision++;
        var audit = request.FamilyActions ? "family_actions" : "shopping_action";
        TelegramAccess.Audit(db, pairing.Id, command.UserId,
            audit + (request.Enabled ? "_enabled" : "_revoked"), clock.GetUtcNow().UtcDateTime);
        await TelegramAccess.SaveAsync(db, ct);
        return new(pairing.Id, request.Enabled ? "Enabled" : "Revoked");
    }

    private async Task<bool> HasCurrentAudienceAsync(TelegramPairingRecord pairing, CancellationToken ct)
    {
        Guid[]? roster;
        try { roster = JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson); }
        catch (JsonException) { return false; }
        if (roster is null || pairing.AttestedAtUtc is null) return false;
        // An unsuccessful opt-in does not mutate the existing read or publication authority.
        var (reason, epoch) = await audience.EvaluateAsync(pairing, roster, ct);
        return reason is null && epoch == pairing.EvidenceEpoch;
    }
}
