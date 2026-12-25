using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

// No inference or household source queries here. Admission records authority for later re-evaluation.
public sealed class TelegramInvocationAdmission(IDomusMindDbContext db, TelegramReadAuthority authority, TelegramPublicationPolicy publications, TimeProvider clock,
    TelegramGroupDocumentAnswers? documents = null, ITelegramShoppingActions? shopping = null,
    TelegramShoppingAuthority? shoppingAuthority = null, TelegramHelp? help = null,
    TelegramFamilyActionPlanning? familyActions = null, ITelegramOwlCoordinator? owl = null, IHomeConversations? homes = null, IHomeActions? homeActions = null)
{
    public async Task<TelegramExecutionRecord?> EvaluateAsync(TelegramOriginalText message,
        long botId, long updateId, long epoch, CancellationToken ct)
    {
        if ((!message.IsMention && message.ReplyToBotMessageId is null) || message.Nonce is not null) return null;
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(
            x => x.BotId == botId && x.ChatId == message.ChatId && x.State == "Verified", ct);
        if (pairing is null) return null;
        var binding = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking().SingleOrDefaultAsync(
            x => x.PairingId == pairing.Id && x.TelegramUserId == message.SenderId && x.RevokedAtUtc == null, ct);
        if (binding is null || binding.FamilyId != pairing.FamilyId || binding.BotId != botId) return null;
        var now = clock.GetUtcNow().UtcDateTime;
        var execution = new TelegramExecutionRecord { Id = Guid.NewGuid(), PairingId = pairing.Id,
            FamilyId = pairing.FamilyId, BotId = botId, UpdateId = updateId, ChatId = pairing.ChatId,
            ReplyToMessageId = message.MessageId, BindingId = binding.Id, PairingGeneration = pairing.Generation,
            BindingRevision = binding.Revision, StreamEpoch = epoch, ReceivedAtUtc = now, BodyExpiresAtUtc = now.AddHours(24) };
        if (message.HelpTopic is not null)
            return help is not null && await help.CurrentAsync(execution, false, ct) is not null ? execution : null;

        if (message.ReplyToBotMessageId is { } replyTo)
        {
            if (familyActions?.Available != true || shopping is null || shoppingAuthority is null
                || message.SentAtUtc < now.AddMinutes(-10)) return null;
            var addressed = await db.Set<TelegramExecutionRecord>().AsNoTracking()
                .Where(row => row.PairingId == pairing.Id && row.ChatId == pairing.ChatId && row.BotId == botId
                    && row.BindingId == binding.Id && row.BindingRevision == binding.Revision
                    && row.PairingGeneration == pairing.Generation && row.StreamEpoch == epoch
                    && row.GrantRevision == pairing.FamilyActionConsentRevision && row.IsFamilyAction
                    && (message.CallbackOrigin == null || row.Id == message.CallbackOrigin))
                .Join(db.Set<TelegramDeliveryPartRecord>().Where(part => part.State == "Confirmed" && part.MessageId == replyTo
                    && part.KeyboardRetirementAttemptedAtUtc == null
                    && (part.KeyboardExpiresAtUtc > now || message.CallbackOrigin == null && part.KeyboardExpiresAtUtc == null)),
                    row => row.Id, part => part.ExecutionId, (row, part) => new
                    { row.Id, row.IsFamilyPolicyRequest, row.IsFamilyTimePrompt, row.ReceivedAtUtc, part.KeyboardExpiresAtUtc })
                .SingleOrDefaultAsync(ct);
            if (addressed is null)
            {
                if (owl is null || message.CallbackOrigin is not null) return null;
                var earlier = await db.Set<TelegramExecutionRecord>().AsNoTracking()
                    .Where(row => row.PairingId == pairing.Id && row.FamilyId == pairing.FamilyId && row.BotId == botId
                        && row.ChatId == pairing.ChatId && row.BindingId == binding.Id && row.BindingRevision == binding.Revision
                        && row.PairingGeneration == pairing.Generation && row.ReceivedAtUtc >= now.AddDays(-30))
                    .Join(db.Set<TelegramDeliveryPartRecord>().Where(part => part.State == "Confirmed" && part.MessageId == replyTo
                            && part.KeyboardExpiresAtUtc == null),
                        row => row.Id, part => part.ExecutionId, (row, part) => (Guid?)row.Id).SingleOrDefaultAsync(ct);
                if (earlier is not { } origin || !await shopping.IsOwlShoppingResultAsync(origin, ct)) return null;
                execution.FamilyPromptId = origin;
                return await TryActionAsync(familyAction: true) ? execution : null;
            }
            execution.FamilyPromptId = addressed.Id;
            if ((addressed.KeyboardExpiresAtUtc > now || addressed.IsFamilyTimePrompt && addressed.ReceivedAtUtc >= now.AddMinutes(-10))
                && await shopping.IsLiveFamilyPromptAsync(addressed.Id, ct))
                return await TryActionAsync(familyAction: true, policyRequest: addressed.IsFamilyPolicyRequest) ? execution : null;

            if (message.CallbackOrigin is not null || addressed.KeyboardExpiresAtUtc is not null
                || !(owl is not null && await shopping.IsOwlShoppingResultAsync(addressed.Id, ct)
                    || TelegramQuestion.Parse(message.Text, TimeZoneInfo.Utc, clock.GetUtcNow()).IsAction
                        && await shopping.IsRecentShoppingResultAsync(addressed.Id, ct))) return null;
            return await TryActionAsync(familyAction: true) ? execution : null;
        }

        var question = TelegramQuestion.Parse(message.Text, TimeZoneInfo.Utc, clock.GetUtcNow());
        if (homes is not null && message.IsMention && TelegramHomeRequest.Parse(message.Text, homeActions is not null) is not null)
            return await AdmitHomeAsync(execution, pairing, binding, epoch, now, ct);
        var documentConsent = TelegramDocumentAnswerConsent.CurrentRevision(pairing);
        var documentQuestion = !question.IsAction
            && TelegramGroupDocumentAnswers.IsExplicitQuestion(message.Text, includeAnswers: documentConsent > 0);
        var familyDecision = TelegramFamilyActionPlanning.Decision(message.Text, pairing.BotUsername);
        var policyDecision = TelegramFamilyActionPlanning.PolicyDecision(message.Text, pairing.BotUsername);
        var owlShopping = owl is not null && (question.PendingShopping
            || TelegramFamilyActionPlanning.IsShoppingResume(message.Text, pairing.BotUsername));
        var shoppingRequest = message.StartsWithBotMention ? TelegramShoppingRequest.Parse(message.Text, pairing.BotUsername) : null;
        if (message.StartsWithBotMention && message.SentAtUtc >= now.AddMinutes(-10) && shopping is not null && shoppingAuthority is not null)
        {
            if (familyActions?.Available == true && (familyDecision is not null
                || !documentQuestion && !TelegramShoppingRequest.IsDecision(message.Text, pairing.BotUsername)
                    && (owlShopping || TelegramFamilyActionPlanning.CanPlan(message.Text, pairing.BotUsername, question)))
                && policyDecision is null && TelegramShoppingAuthority.ConsentIsCurrent(pairing, familyAction: true)
                && await TryActionAsync(familyAction: true)) return execution;
            if (familyActions?.Available == true && !TelegramShoppingAuthority.ConsentIsCurrent(pairing, familyAction: true)
                && (policyDecision is not null || familyDecision is null && !documentQuestion
                    && TelegramFamilyActionPlanning.CanPlan(message.Text, pairing.BotUsername, question)
                    && !TelegramShoppingRequest.IsDecision(message.Text, pairing.BotUsername))
                && await TryActionAsync(familyAction: true, policyRequest: true)) return execution;
            if (shoppingRequest is not null && await TryActionAsync(familyAction: false)) return execution;
        }
        if (policyDecision is not null || familyDecision is not null || TelegramShoppingRequest.IsDecision(message.Text, pairing.BotUsername)) return null;
        if (documents is not null && documentQuestion)
        {
            execution.IsDocumentSearch = true;
            // Document executions pin their own approval revision. They have no Agenda or Lists grant.
            execution.GrantRevision = documentConsent;
            return await documents.IsCurrentAsync(execution, null, ct) ? execution : null;
        }
        var directHouseholdRead = !question.NeedsInference && question.Capability is "Agenda" or "Lists" or "Assets";
        var grants = await db.Set<TelegramReadGrantRecord>().AsNoTracking()
            .Where(x => x.PairingId == pairing.Id && x.FamilyId == pairing.FamilyId
                && x.RevokedAtUtc == null && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now)
                && x.PairingGeneration == pairing.Generation).ToListAsync(ct);
        var grant = directHouseholdRead || question.IsAction
            ? grants.SingleOrDefault(x => x.ExpiresAtUtc == null && (question.IsAction
                || TelegramReadScope.Parse(x)?.Allows(question.Capability!) == true))
            : null;
        grant ??= grants.SingleOrDefault(x => x.ExpiresAtUtc != null);
        if (grant is null) return null;
        var authorized = await authority.AuthorizeAsync(grant.Id, binding.Id, ct);
        if (authorized is null || authorized.Pairing.Generation != pairing.Generation
            || authorized.Grant.Revision != grant.Revision || authorized.Pairing.EvidenceEpoch != epoch) return null;
        execution.GrantId = grant.Id;
        execution.GrantRevision = grant.Revision;
        return execution;

        async Task<bool> TryActionAsync(bool familyAction, bool policyRequest = false)
        {
            execution.IsShoppingAction = true;
            execution.IsFamilyAction = familyAction;
            execution.IsFamilyPolicyRequest = policyRequest;
            execution.GrantId = pairing.Id;
            execution.GrantRevision = TelegramShoppingAuthority.ConsentRevision(pairing, familyAction);
            if (await shoppingAuthority!.CurrentAsync(execution, true, ct) is not null) return true;
            execution.IsShoppingAction = false;
            execution.IsFamilyAction = false;
            execution.IsFamilyPolicyRequest = false;
            execution.GrantId = Guid.Empty;
            execution.GrantRevision = 0;
            return false;
        }
    }

    // A home question needs the verified group, a bound member and one current read grant of the pairing. It needs no read
    // capability: opening the home is the consent for reading it (BR-HOME-ACCESS), which the Operation port rechecks.
    private async Task<TelegramExecutionRecord?> AdmitHomeAsync(TelegramExecutionRecord execution, TelegramPairingRecord pairing,
        TelegramIdentityBindingRecord binding, long epoch, DateTime now, CancellationToken ct)
    {
        var grants = await db.Set<TelegramReadGrantRecord>().AsNoTracking()
            .Where(x => x.PairingId == pairing.Id && x.FamilyId == pairing.FamilyId && x.RevokedAtUtc == null
                && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now) && x.PairingGeneration == pairing.Generation).ToListAsync(ct);
        var grant = grants.SingleOrDefault(x => x.ExpiresAtUtc == null) ?? grants.SingleOrDefault(x => x.ExpiresAtUtc != null);
        if (grant is null) return null;
        var authorized = await authority.AuthorizeAsync(grant.Id, binding.Id, ct);
        if (authorized is null || authorized.Pairing.Generation != pairing.Generation
            || authorized.Grant.Revision != grant.Revision || authorized.Pairing.EvidenceEpoch != epoch) return null;
        execution.GrantId = grant.Id;
        execution.GrantRevision = grant.Revision;
        return execution;
    }

    public async Task<bool> IsCurrentAsync(TelegramExecutionRecord execution, CancellationToken ct)
    {
        if (TelegramHelp.IsExecution(execution))
            return help is not null && await help.CurrentAsync(execution, false, ct) is not null;

        if (execution.IsShoppingAction)
            return shopping is not null && shoppingAuthority is not null
                && (!execution.IsFamilyAction || familyActions?.Available == true)
                && await shoppingAuthority.CurrentAsync(execution, false, ct) is not null;

        var now = clock.GetUtcNow().UtcDateTime;
        return await db.Set<TelegramPairingRecord>().AnyAsync(x => x.Id == execution.PairingId
                && x.State == "Verified" && x.Generation == execution.PairingGeneration && x.EvidenceEpoch == execution.StreamEpoch, ct)
            && (execution.JobId is not null ? await publications.IsCurrentAsync(execution, ct)
                : execution.BindingId is not null && await db.Set<TelegramIdentityBindingRecord>().AnyAsync(x => x.Id == execution.BindingId
                    && x.RevokedAtUtc == null && x.Revision == execution.BindingRevision, ct))
            && (execution.IsDocumentSearch
                ? documents is not null && execution.JobId is null && execution.GrantId == Guid.Empty
                : await db.Set<TelegramReadGrantRecord>().AnyAsync(x => x.Id == execution.GrantId
                && x.RevokedAtUtc == null && x.Revision == execution.GrantRevision
                && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now), ct));
    }
}
