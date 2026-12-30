using DomusMind.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

// No inference or household source queries here. Admission records authority for later re-evaluation.
public sealed class TelegramInvocationAdmission(IDomusMindDbContext db, TelegramReadAuthority authority, TelegramPublicationPolicy publications, TimeProvider clock,
    TelegramGroupDocumentAnswers? documents = null, ITelegramShoppingActions? shopping = null,
    TelegramShoppingAuthority? shoppingAuthority = null, TelegramHelp? help = null)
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

        var command = TelegramDirectCommands.Parse(message.Text, pairing.BotUsername);
        if (message.ReplyToBotMessageId is { } replyTo)
        {
            var addressed = await db.Set<TelegramExecutionRecord>().AsNoTracking()
                .Where(row => row.PairingId == pairing.Id && row.ChatId == pairing.ChatId && row.BotId == botId
                    && row.BindingId == binding.Id && row.BindingRevision == binding.Revision
                    && row.PairingGeneration == pairing.Generation && row.StreamEpoch == epoch
                    && (message.CallbackOrigin == null || message.CallbackOrigin == Guid.Empty || row.Id == message.CallbackOrigin))
                .Join(db.Set<TelegramDeliveryPartRecord>().Where(part => part.State == "Confirmed" && part.MessageId == replyTo),
                    row => row.Id, part => part.ExecutionId, (row, part) => new { row, part.KeyboardExpiresAtUtc })
                .SingleOrDefaultAsync(ct);
            if (addressed is null) return null;
            if (message.CallbackOrigin == Guid.Empty)
            {
                if (addressed.row.IsShoppingAction || addressed.KeyboardExpiresAtUtc is not { } expiry || expiry <= now) return null;
                execution.FamilyPromptId = addressed.row.Id;
            }
            else if (message.CallbackOrigin is not null && message.Text == TelegramFamilyInteraction.ConfirmAgendaAssignment)
            {
                if (addressed.row.IsShoppingAction || addressed.KeyboardExpiresAtUtc is not { } expiry || expiry <= now) return null;
                execution.FamilyPromptId = addressed.row.Id;
            }
            else if (message.CallbackOrigin is not null && command is null)
            {
                if (!addressed.row.IsFamilyAction || addressed.KeyboardExpiresAtUtc <= now || shopping is null || shoppingAuthority is null
                    || !await shopping.IsLiveFamilyPromptAsync(addressed.row.Id, ct)) return null;
                execution.FamilyPromptId = addressed.row.Id;
                execution.IsShoppingAction = true;
                execution.IsFamilyAction = true;
                execution.IsFamilyPolicyRequest = addressed.row.IsFamilyPolicyRequest;
                execution.GrantId = pairing.Id;
                execution.GrantRevision = pairing.FamilyActionConsentRevision;
                return await shoppingAuthority.CurrentAsync(execution, true, ct) is not null ? execution : null;
            }
        }

        var grants = await db.Set<TelegramReadGrantRecord>().AsNoTracking()
            .Where(x => x.PairingId == pairing.Id && x.FamilyId == pairing.FamilyId && x.RevokedAtUtc == null
                && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now) && x.PairingGeneration == pairing.Generation).ToListAsync(ct);
        var candidates = command is { } direct
            ? grants.OrderByDescending(grant => TelegramReadScope.Parse(grant)?.Allows(TelegramDirectCommands.Capability(direct)) == true)
                .ThenBy(grant => grant.ExpiresAtUtc.HasValue)
            : grants.OrderByDescending(grant => grant.AllowInference).ThenBy(grant => grant.ExpiresAtUtc.HasValue);
        foreach (var grant in candidates)
        {
            var authorized = await authority.AuthorizeAsync(grant.Id, binding.Id, ct);
            if (authorized is null || authorized.Pairing.Generation != pairing.Generation
                || authorized.Grant.Revision != grant.Revision || authorized.Pairing.EvidenceEpoch != epoch) continue;
            execution.GrantId = grant.Id;
            execution.GrantRevision = grant.Revision;
            return execution;
        }
        return null;
    }

    public async Task<bool> IsCurrentAsync(TelegramExecutionRecord execution, CancellationToken ct)
    {
        if (TelegramHelp.IsExecution(execution))
            return help is not null && await help.CurrentAsync(execution, false, ct) is not null;

        if (execution.IsShoppingAction)
            return shopping is not null && shoppingAuthority is not null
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
