using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed partial class TelegramConversationTools
{
    internal sealed record StagedOffer(TelegramProducedAnswer Answer, long? FamilyActionRevision = null);

    private static TelegramToolResult? PlanOffer(TelegramPlanOffer? input) =>
        input is not null && TelegramFamilyIntentParser.BoundedText(input.Title, 800)
            && !string.IsNullOrWhiteSpace(input.Title) && ValidPlanOperation(input)
            && (input.Participants is null || input.Participants.All(name => string.IsNullOrWhiteSpace(name) || TelegramFamilyIntentParser.BoundedText(name, 160)))
            ? Reply("A Plan may be offered for confirmation.", TelegramToolNames.OfferPlan, input) : null;

    private static bool ValidPlanOperation(TelegramPlanOffer plan)
    {
        if (plan.Operation != "move" && (plan.EndDate.HasValue || plan.EndTime.HasValue)) return false;
        if (plan.EndTime.HasValue && !plan.EndDate.HasValue) return false;
        if (plan.Operation is null or "create")
            return plan.Date is { } date && date != default && plan.Time.HasValue
                && !plan.SameTime && plan.OriginalDate is null && plan.OriginalTime is null;
        if (plan.Participants is not null) return false;
        return plan.Operation switch
        {
            "cancel" => plan.Date is null && plan.Time is null && !plan.SameTime,
            "move" => plan.Date is { } date && date != default && plan.SameTime != plan.Time.HasValue,
            _ => false,
        };
    }

    private static TelegramToolResult? ShoppingOffer(TelegramShoppingOffer? input) =>
        ToShoppingIntent(input) is not null ? Reply("The core applies this shopping change or asks the requester first, and sends the answer. Do not write it yourself.", TelegramToolNames.OfferShopping, input) : null;

    private static TelegramToolResult? HomeOffer(TelegramHomeActionToolRequest? input)
    {
        if (input is null || !ValidRoom(input.Room, input.Home, input.Kind)) return null;
        if (input.Actions is { } actions)
        {
            if (input.Home is not { Length: > 0 } || input.Verb is not null || input.Room is not null ||
                input.Kind is not null || input.EntityId is not null || actions.Length is < 1 or > 2 ||
                actions.Any(action => action?.EntityId is not { Length: > 0 and <= 255 } ||
                    action.Operation is not { Length: > 0 and <= 100 } ||
                    action.Arguments.ValueKind != JsonValueKind.Object || action.Arguments.GetRawText().Length > 4096))
                return null;
        }
        else if (Verb(input.Verb) is null || input.EntityId is { Length: > 255 } ||
            input.EntityId is null && (string.IsNullOrWhiteSpace(input.Room) || string.IsNullOrWhiteSpace(input.Kind)))
            return null;

        return Reply("An action may be offered for confirmation.", ToolNames.OfferHomeAction, input);
    }

    private static TelegramFamilyIntent? ToShoppingIntent(TelegramShoppingOffer? input)
    {
        if (input is null || !TelegramFamilyIntentParser.BoundedText(input.List, 160)) return null;
        if (input is { Operation: "create", Items: null, Purchased: null }) return new TelegramFamilyIntent.CreateShoppingList(input.List!);
        if (input.Items is not { } items || !ShoppingChanges.ValidProducts(
            items.Select(item => item is null ? null! : new ShoppingProduct(item.Name, item.Quantity, item.Note)).ToArray())) return null;
        return input.Operation switch
        {
            "add" when input.Purchased is null => new TelegramFamilyIntent.AddShoppingProducts(input.List,
                items.Select(item => new TelegramShoppingProduct(item.Name, item.Quantity, item.Note)).ToArray()),
            "mark" or "unmark" or "remove" when input.Purchased == (input.Operation == "mark" ? true : null)
                && items.All(item => item.Quantity is null && item.Note is null) =>
                new TelegramFamilyIntent.PurchaseShoppingProducts(input.List, items.Select(item => item.Name).ToArray(), input.Operation),
            _ => null,
        };
    }

    internal async Task<StagedOffer?> PrepareAsync(TelegramExecutionRecord row, TelegramToolEvidence chosen, TelegramConversationText copy, string language, bool showFirst, CancellationToken ct)
    {
        if (await AccessAsync(row, ct) is not { } access) return null;
        if (chosen.Tool == ToolNames.OfferHomeAction && homeActions is not null
            && chosen.Data.Deserialize<TelegramHomeActionToolRequest>(Wire) is { } home && HomeOffer(home) is not null)
        {
            var asker = Asker(row, access);
            var answer = home.Actions is { } actions
                ? await homeActions.OfferBatchAsync(asker, new(home.Home!, actions.Select(action =>
                    new HomeDeviceActionRequest(action.EntityId, action.Operation, action.Arguments, action.UseMaximumIfLower)).ToArray()), ct)
                : await homeActions.OfferAsync(asker, new(home.Room, home.Kind, Verb(home.Verb)!.Value, home.Home, home.EntityId), ct);
            if (answer.Offer is not { } offer)
                return new(new([TelegramHomeAnswers.RenderOffer(answer)], "DomusMind"));
            var buttons = new TelegramInlineButton[]
            {
                new("Confirm", CallbackData: $"ha:{offer.Code}y"),
                new("Cancel", CallbackData: $"ha:{offer.Code}x"),
            };
            return new(new([$"{offer.Description}. Nothing has been sent yet."], "DomusMind",
                OfferExpiresAtUtc: offer.ExpiresAt.UtcDateTime, Buttons: buttons,
                ToolEvidence: [HomeActionEvidence(offer.Code)]));
        }
        var intent = chosen.Tool switch
        {
            TelegramToolNames.OfferPlan when access.Scope.Allows("Agenda") && chosen.Data.Deserialize<TelegramPlanOffer>(Wire) is { } plan
                => plan.Operation is "move" or "cancel"
                    ? new ChangePlan(plan.Title, plan.OriginalDate, plan.OriginalTime, plan.Date, plan.Time, plan.SameTime, plan.EndDate, plan.EndTime)
                    : new TelegramFamilyIntent.CreateSelfAgendaEvent(plan.Title, plan.Date!.Value, plan.Time!.Value, plan.Participants),
            TelegramToolNames.OfferShopping when access.Scope.Allows("Lists") => ToShoppingIntent(chosen.Data.Deserialize<TelegramShoppingOffer>(Wire)),
            _ => null,
        };
        if (intent is null || shopping is null) return null;
        var policy = !TelegramShoppingAuthority.ConsentIsCurrent(access.Pairing, familyAction: true);
        if (intent is ChangePlan && access.Pairing.FamilyActionDisclosureRevision != TelegramShoppingAuthority.CurrentFamilyActionDisclosure)
            policy = true;
        if (intent is TelegramFamilyIntent.AddShoppingProducts or TelegramFamilyIntent.PurchaseShoppingProducts)
        {
            policy = !TelegramShoppingAuthority.CanChangeShoppingProducts(access.Pairing);
        }
        if (policy && access.RequesterUserId != access.Pairing.ManagerUserId)
            return intent is ChangePlan ? new(new([PlanText.In(language).Manager], "DomusMind")) : null;
        var forOffer = AsDocument(row, access.Pairing.FamilyActionConsentRevision);
        forOffer.GrantId = row.PairingId;
        forOffer.IsDocumentSearch = false;
        forOffer.IsShoppingAction = true;
        forOffer.IsFamilyAction = true;
        forOffer.IsFamilyPolicyRequest = policy;
        forOffer.ProcessOwnerId = row.ProcessOwnerId;
        forOffer.BodyExpiresAtUtc = row.BodyExpiresAtUtc;
        var replaces = chosen.Tool == TelegramToolNames.OfferPlan
            ? chosen.Data.Deserialize<TelegramPlanOffer>(Wire)?.ReplacesPendingPlan : null;
        if (intent is ChangePlan && row.FamilyPromptId is { } addressed)
        {
            if (replaces.HasValue && replaces != addressed) return new(new([copy.ReplacedOfferUnavailable], "DomusMind"));
            replaces = addressed;
        }
        if (await shopping.OfferAgentAsync(forOffer, intent, row.GrantId, copy.ReplacedOfferUnavailable, showFirst, ct, replaces) is not { } offerAnswer) return null;
        return offerAnswer.ForceReply
            ? new(offerAnswer)
            : new(offerAnswer with { IsFamilyPolicyOffer = policy }, forOffer.GrantRevision);
    }

    internal async Task<TelegramProducedAnswer?> ConfirmHomeAsync(TelegramExecutionRecord row, string decision, CancellationToken ct)
    {
        if (homeActions is null || decision.Length != 17 || decision[..16].Any(c => !char.IsAsciiHexDigit(c))
            || decision[^1] is not ('x' or 'y') || await AccessAsync(row, ct) is not { } access) return null;
        var asker = Asker(row, access);
        var result = decision[^1] == 'y'
            ? await homeActions.ConfirmWithAuthorityAsync(asker, decision[..16],
                async token => await AccessAsync(row, token) is { } current && current.RequesterUserId == asker.UserId, ct) : await homeActions.CancelAsync(asker, decision[..16], ct);
        return new([TelegramHomeAnswers.RenderDecision(result with { Description = null })], "DomusMind",
            ToolEvidence: result.Reported is not null || result.Targets is not null ? [HomeActionEvidence(decision[..16])] : null);
    }

    private static TelegramToolEvidence HomeActionEvidence(string code) =>
        new("home-action", JsonSerializer.SerializeToElement(code, Wire));

    private static HomeActionVerb? Verb(string? verb) => verb switch
    {
        "turn_on" => HomeActionVerb.TurnOn,
        "turn_off" => HomeActionVerb.TurnOff,
        "open" => HomeActionVerb.Open,
        "close" => HomeActionVerb.Close,
        "lock" => HomeActionVerb.Lock,
        "unlock" => HomeActionVerb.Unlock,
        _ => null,
    };
}
