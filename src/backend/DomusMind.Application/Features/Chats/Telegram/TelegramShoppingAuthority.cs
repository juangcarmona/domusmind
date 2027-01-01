using System.Text.Json;
using DomusMind.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record AuthorizedTelegramShopping(TelegramPairingRecord Pairing, TelegramIdentityBindingRecord Binding,
    IReadOnlyList<TelegramIdentityBindingRecord> Roster, bool ActorIsManager);

public sealed class TelegramShoppingAuthority(IDomusMindDbContext db, TelegramAccess access, TelegramAudiencePolicy audience)
{
    public const int ListAndPlanDisclosure = 2;
    public const int ShoppingDisclosure = 3;
    public const int CurrentFamilyActionDisclosure = 4;

    public static bool CanChangeShoppingProducts(TelegramPairingRecord pairing) =>
        ConsentIsCurrent(pairing, familyAction: true) && pairing.FamilyActionDisclosureRevision is ShoppingDisclosure or CurrentFamilyActionDisclosure;
    public static Guid? Authorizer(TelegramPairingRecord pairing, bool familyAction) =>
        familyAction ? pairing.FamilyActionAuthorizerUserId : pairing.ShoppingAuthorizerUserId;

    public static long ConsentRevision(TelegramPairingRecord pairing, bool familyAction) =>
        familyAction ? pairing.FamilyActionConsentRevision : pairing.ShoppingConsentRevision;

    public static bool ConsentIsCurrent(TelegramPairingRecord pairing, bool familyAction = false) =>
        pairing.State == "Verified" && Authorizer(pairing, familyAction).HasValue
        && (!familyAction || pairing.FamilyActionDisclosureRevision is ListAndPlanDisclosure or ShoppingDisclosure or CurrentFamilyActionDisclosure)
        && (familyAction ? pairing.FamilyActionConsentGeneration : pairing.ShoppingConsentGeneration) == pairing.Generation;

    public async Task<AuthorizedTelegramShopping?> CurrentAsync(TelegramExecutionRecord execution, bool checkLiveAudience,
        CancellationToken ct)
    {
        if (!execution.IsShoppingAction || execution.JobId is not null || execution.BindingId is null) return null;
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == execution.PairingId && x.Id == execution.GrantId && x.FamilyId == execution.FamilyId
            && x.BotId == execution.BotId && x.ChatId == execution.ChatId && x.State == "Verified"
            && x.Generation == execution.PairingGeneration && x.EvidenceEpoch == execution.StreamEpoch
            && (execution.IsFamilyAction ? x.FamilyActionConsentRevision : x.ShoppingConsentRevision) == execution.GrantRevision
            && x.AttestedAtUtc != null, ct);
        if (pairing is null || (execution.IsFamilyPolicyRequest
            ? !execution.IsFamilyAction || pairing.FamilyActionDisclosureRevision == CurrentFamilyActionDisclosure
            : !ConsentIsCurrent(pairing, execution.IsFamilyAction))) return null;

        Guid[]? ids;
        try { ids = JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson); }
        catch (JsonException) { return null; }
        if (ids is not { Length: > 0 and <= 100 } || ids.Distinct().Count() != ids.Length
            || !ids.Contains(execution.BindingId.Value)) return null;
        var bindings = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking().Where(binding =>
            ids.Contains(binding.Id) && binding.PairingId == pairing.Id && binding.FamilyId == pairing.FamilyId
            && binding.BotId == pairing.BotId && binding.RevokedAtUtc == null).ToListAsync(ct);
        var actor = bindings.SingleOrDefault(x => x.Id == execution.BindingId && x.Revision == execution.BindingRevision);
        if (actor is null || bindings.Count != ids.Length
            || bindings.Select(binding => binding.PersonId).Distinct().Count() != ids.Length) return null;
        try
        {
            if (checkLiveAudience)
            {
                var proof = await audience.EvaluateAsync(pairing, ids, ct);
                if (proof.Reason is not null || proof.Epoch != execution.StreamEpoch) return null;
            }
            else
            {
                await access.RequireManagerAsync(pairing.FamilyId, pairing.ManagerUserId, ct);
                foreach (var binding in bindings)
                {
                    if ((await access.RequireMemberAsync(pairing.FamilyId, binding.UserId, ct)).PersonId != binding.PersonId)
                        return null;
                }
            }

            if (!execution.IsFamilyPolicyRequest)
                await access.RequireManagerAsync(pairing.FamilyId, Authorizer(pairing, execution.IsFamilyAction)!.Value, ct);
            var member = await access.RequireMemberAsync(pairing.FamilyId, actor.UserId, ct);
            if (member.PersonId != actor.PersonId) return null;
            return await db.Set<TelegramPairingRecord>().AnyAsync(x => x.Id == pairing.Id && x.Revision == pairing.Revision, ct)
                ? new(pairing, actor, bindings, member.IsManager) : null;
        }
        catch (UnauthorizedAccessException) { return null; }
    }
}


public interface ITelegramShoppingActions
{
    Task<TelegramProducedAnswer?> OfferAgentAsync(TelegramExecutionRecord execution, TelegramFamilyIntent intent, Guid conversationGrantId,
        string replacedOfferUnavailable, bool showFirst, CancellationToken ct, Guid? replacesPendingPlan = null) => Task.FromResult<TelegramProducedAnswer?>(null);
    Task<bool> AcceptsAsync(Guid origin, string choice, bool isReply, CancellationToken ct);
    Task<TelegramProducedAnswer?> ProduceAsync(TelegramExecutionRecord execution, string original, CancellationToken ct);
    Task<bool> IsEvidenceCurrentAsync(TelegramExecutionRecord execution, IReadOnlyList<TelegramShoppingEvidence>? evidence, CancellationToken ct);
    Task<bool> IsAgendaEvidenceCurrentAsync(TelegramExecutionRecord execution, TelegramAgendaActionEvidence? evidence, CancellationToken ct);
}
public sealed record TelegramShoppingEvidence(Guid ListId, string? DisplayName, DateTime? OfferExpiresAtUtc = null,
    bool RequiresListsRead = false, IReadOnlyList<Guid>? ItemIds = null, bool Purchased = false);
public sealed record TelegramAgendaActionEvidence(Guid PlanId, DateOnly Date, TimeOnly Time, string Title, Guid[]? ParticipantIds = null);
