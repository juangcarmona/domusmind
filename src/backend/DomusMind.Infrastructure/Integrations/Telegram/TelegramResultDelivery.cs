using DomusMind.Modules.Platform.Contracts;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramResultDelivery(DomusMindDbContext db, TelegramStreamStore streams,
    TelegramProcessIdentity process, TelegramReadAuthority authority, TelegramInvocationAdmission admission,
    ITelegramMessages messages, ITelegramTransientBodies bodies, ITelegramPairingInvalidator invalidator,
    TelegramExecutionFinalizer finalizer, TelegramSendPacer pacer, TelegramPublicationPolicy publications, TimeProvider clock,
    TelegramGroupDocumentAnswers? documents = null, TelegramShoppingAuthority? shoppingAuthority = null,
    ITelegramShoppingActions? shopping = null, TelegramHelp? help = null, IHomeConversations? homes = null, IRememberedFactEvidence? rememberedFacts = null, TelegramConversationTools? toolEvidence = null, TelegramConversationMemory? memory = null)
{
    public async Task DeliverAsync(Guid id, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            var row = await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id
                && x.ProcessOwnerId == process.Id && x.State == "Produced", ct);
            if (row is null) return;
            var now = clock.GetUtcNow().UtcDateTime;
            if (row.BodyExpiresAtUtc <= now || row.SourceSentAtUtc.AddMinutes(30) < now)
            { await finalizer.CloseAsync(id, "Skipped", "invocation_expired", ct); return; }
            var body = bodies.Read(id, "result", row.ResultCiphertext, row.BodyExpiresAtUtc);
            TelegramProducedAnswer? result;
            try { result = body is null ? null : JsonSerializer.Deserialize<TelegramProducedAnswer>(body); }
            catch (JsonException) { result = null; }
            if (result is null || result.Parts.Count is < 1 or > 4 || result.Parts.Any(x => string.IsNullOrEmpty(x) || x.Length > 3500))
            { await finalizer.CloseAsync(id, "Failed", "payload_unavailable", ct); return; }
            using var pacing = await pacer.EnterAsync(row.BotId, row.ChatId, ct);
            if (!await CanDeliverAsync(row, result, ct))
            { await finalizer.CloseAsync(id, "Cancelled", "authorization_revoked", ct); return; }
            if (await publications.DeliveryReasonAsync(row, ct) is { } blocked)
            { await finalizer.WaitOrSkipAsync(row, blocked, null, ct); return; }
            var claim = Guid.NewGuid(); var part = await ClaimAsync(row, claim, ct);
            if (part is null) return;
            var index = part.Index;
            if (index < 0 || index >= result.Parts.Count)
            { await finalizer.CloseAsync(id, "Failed", "part_invalid", ct, true); return; }
            // Final external evidence is fresh per part, outside the short database claim transaction.
            if (!await CanDeliverAsync(row, result, ct))
            { await finalizer.CloseAsync(id, "Cancelled", "authorization_revoked", ct, true); return; }
            var sendNow = clock.GetUtcNow().UtcDateTime;
            if (row.BodyExpiresAtUtc <= sendNow || row.SourceSentAtUtc.AddMinutes(30) < sendNow || result.OfferExpiresAtUtc <= sendNow)
            { await finalizer.CloseAsync(id, "Skipped", "invocation_expired", ct, true); return; }
            if (await publications.DeliveryReasonAsync(row, ct) is { } blockedAtSend)
            { await finalizer.WaitOrSkipAsync(row, blockedAtSend, claim, ct); return; }
            if (result.HomeDisclosure is { } disclosure && !await IsHomeDisclosureCurrentAsync(row, disclosure, ct))
            { await finalizer.CloseAsync(id, "Cancelled", "authorization_revoked", ct, true); return; }
            var text = result.Parts[index];
            if ((result.ToolEvidence is { Count: > 0 } || result.ConversationGrantId.HasValue)
                && (toolEvidence is null || !await toolEvidence.IsCurrentAsync(row, result.ToolEvidence ?? [],
                    result.Producer == "DomusMind", result.ConversationGrantId, ct)))
            { await finalizer.CloseAsync(id, "Cancelled", "authorization_revoked", ct, true); return; }
            if (result.FactEvidence is { Count: > 0 } evidence)
            {
                if (rememberedFacts is null
                    || await rememberedFacts.ReadCurrentAsync(new(row.FamilyId, null), evidence, ct) is not { } reminders)
                { await finalizer.CloseAsync(id, "Cancelled", "authorization_revoked", ct, true); return; }

                if (row.IsFamilyAction)
                    text += "\n\nRecordatorios de la familia\n" + string.Join("\n", reminders.Select(reminder => "• " + reminder.ReplaceLineEndings(" ")));
                if (text.Length > 3500)
                { await finalizer.CloseAsync(id, "Failed", "part_invalid", ct, true); return; }
            }
            if (result.RequiresHistory && (memory is null || !await memory.HasRequestAsync(row, ct)))
            { await finalizer.CloseAsync(id, "Cancelled", "authorization_revoked", ct, true); return; }
            var replyTo = row.JobId is null ? (long?)row.ReplyToMessageId : null;
            TelegramSendResult outcome;
            var interactive = row.JobId is null && result.FormatText;
            // Selective ForceReply also targets mentions. Keep the replied-to sender its only target.
            var format = interactive ? TelegramInteractiveText.Parse(result.ForceReply ? text.Replace('@', '＠') : text) : null;
            if (part.KeyboardCiphertext is not null)
            {
                var keyboard = bodies.Read(row.Id, "keyboard", part.KeyboardCiphertext, row.BodyExpiresAtUtc);
                if (keyboard is null)
                { await finalizer.CloseAsync(id, "Failed", "payload_unavailable", ct, true); return; }
                var buttons = JsonSerializer.Deserialize<TelegramInlineButton[]>(keyboard)!;
                outcome = interactive ? await messages.SendInteractiveAsync(row.ChatId, format!.Text, replyTo,
                    buttons, format.Bold, false, ct) : await messages.SendWithButtonsAsync(row.ChatId, text, replyTo, buttons, ct);
            }
            else outcome = interactive ? await messages.SendInteractiveAsync(row.ChatId, format!.Text, replyTo,
                null, format.Bold, result.ForceReply && index == 0, ct) : await messages.SendPlainAsync(row.ChatId, text, replyTo, ct);
            if (!await CommitAsync(row, index, claim, outcome, format?.Text ?? text, result.OfferExpiresAtUtc.HasValue, ct)) { bodies.Forget(id); return; }
            if (outcome.Outcome != "Confirmed") return;
        }
    }

    private async Task<bool> IsHomeDisclosureCurrentAsync(TelegramExecutionRecord row, IReadOnlyList<HomeReadRevision> disclosure,
        CancellationToken ct)
    {
        if (homes is null || row.BindingId is not { } bindingId || row.JobId is not null) return false;
        var user = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking()
            .Where(binding => binding.Id == bindingId && binding.PairingId == row.PairingId && binding.FamilyId == row.FamilyId
                && binding.Revision == row.BindingRevision && binding.RevokedAtUtc == null)
            .Select(binding => (Guid?)binding.UserId).SingleOrDefaultAsync(ct);
        return user is { } userId && await homes.IsDisclosureCurrentAsync(
            new HomeAsker(row.FamilyId, userId, HomeChannel.Telegram, row.PairingId), disclosure, ct);
    }

    private async Task<bool> CanDeliverAsync(TelegramExecutionRecord row, TelegramProducedAnswer result, CancellationToken ct)
    {
        if (TelegramHelp.IsExecution(row))
            return help is not null && await help.CanDeliverAsync(row, result, ct);

        if (row.IsShoppingAction)
            return shoppingAuthority is not null && shopping is not null && await admission.IsCurrentAsync(row, ct)
                && (result.OfferExpiresAtUtc is null || result.OfferExpiresAtUtc > clock.GetUtcNow().UtcDateTime)
                && await shoppingAuthority.CurrentAsync(row, true, ct) is not null
                && await shopping.IsAgendaEvidenceCurrentAsync(row, result.AgendaActionEvidence, ct)
                && await shopping.IsEvidenceCurrentAsync(row, result.ShoppingEvidence, ct);
        if (row.IsDocumentSearch)
            return documents is not null && await admission.IsCurrentAsync(row, ct)
                && await documents.IsCurrentAsync(row, result.DocumentEvidence, ct);
        var current = await authority.AuthorizeAsync(row.GrantId, row.BindingId, ct);
        return current is not null
            && await admission.IsCurrentAsync(row, ct);
    }

    private async Task<TelegramDeliveryPartRecord?> ClaimAsync(TelegramExecutionRecord expected, Guid claim, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var stream = await streams.LockAsync(expected.BotId, ct);
        if (!streams.Owns(stream, process.Id, expected.StreamEpoch)) return null;
        var row = await db.Set<TelegramExecutionRecord>().SingleOrDefaultAsync(x => x.Id == expected.Id
            && x.State == "Produced" && x.Revision == expected.Revision && x.ProcessOwnerId == process.Id, ct);
        if (row is null || !await admission.IsCurrentAsync(row, ct)) return null;
        var part = await db.Set<TelegramDeliveryPartRecord>().Where(x => x.ExecutionId == row.Id && x.State != "Confirmed")
            .OrderBy(x => x.Index).FirstOrDefaultAsync(ct);
        if (part?.State != "Pending" || part.NextAttemptAtUtc > clock.GetUtcNow().UtcDateTime) return null;
        var now = clock.GetUtcNow().UtcDateTime;
        part.State = "Sending"; part.ClaimId = claim; part.AttemptedAtUtc = now; part.AttemptCount++; part.Revision++;
        row.State = "Sending"; row.ClaimId = claim; row.ClaimExpiresAtUtc = now.AddMinutes(2); row.Revision++;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return part;
    }

    private async Task<bool> CommitAsync(TelegramExecutionRecord expected, int index, Guid claim, TelegramSendResult outcome, string text, bool proposal, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await db.Set<TelegramExecutionRecord>().FromSqlInterpolated(
            $"SELECT * FROM telegram_executions WHERE id = {expected.Id} FOR UPDATE").SingleAsync(ct);
        if (row.State != "Sending" || row.ClaimId != claim || row.ProcessOwnerId != process.Id) return false;
        var part = await db.Set<TelegramDeliveryPartRecord>().SingleAsync(x => x.ExecutionId == row.Id && x.Index == index, ct);
        if (part.State != "Sending" || part.ClaimId != claim) return false;
        part.State = outcome.Outcome == "Confirmed" ? "Confirmed" : outcome.Outcome == "Rejected" ? "Failed" : "Uncertain";
        part.MessageId = outcome.Outcome == "Confirmed" ? outcome.MessageId : null;
        part.Reason = outcome.Reason; part.ClaimId = null; part.Revision++;
        if (row.JobId is null)
        {
            part.KeyboardCiphertext = null;
            if (memory is not null && outcome is { Outcome: "Confirmed", MessageId: { } sent })
                await memory.RecordAnswerAsync(row, sent, text, proposal, ct);
        }
        row.ClaimId = null; row.ClaimExpiresAtUtc = null; row.Revision++;
        if (outcome.PausePairing) await invalidator.PauseAsync(row.PairingId, outcome.Reason, ct);
        if (row.JobId is not null && outcome.Outcome == "Rejected" && outcome.Retryable && !outcome.PausePairing
            && row.RetryCount < 3 && await admission.IsCurrentAsync(row, ct))
        {
            var next = clock.GetUtcNow().UtcDateTime.Add(TelegramPublicationTiming.RetryDelay(row.RetryCount + 1,
                outcome.RetryAfterSeconds, System.Security.Cryptography.RandomNumberGenerator.GetInt32(1001)));
            // A retry that quiet hours reach is not lost: the next attempt makes it wait until they end.
            if (next <= row.SourceSentAtUtc.AddMinutes(30))
            {
                row.RetryCount++; row.State = "Produced"; part.State = "Pending"; part.NextAttemptAtUtc = next;
                await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return true;
            }
        }
        if (outcome.Outcome == "Confirmed" && await db.Set<TelegramDeliveryPartRecord>()
            .AnyAsync(x => x.ExecutionId == row.Id && x.Index > index && x.State == "Pending", ct)) row.State = "Produced";
        else
        {
            var partial = await db.Set<TelegramDeliveryPartRecord>().AnyAsync(x => x.ExecutionId == row.Id && x.Index < index && x.State == "Confirmed", ct);
            row.State = part.State; row.Reason = partial && part.State == "Uncertain" ? "partial_uncertain"
                : partial && part.State == "Failed" ? "partial_failed" : outcome.Reason;
            row.InputCiphertext = row.ResultCiphertext = null;
            await db.Set<TelegramDeliveryPartRecord>().Where(x => x.ExecutionId == row.Id && x.Index > index && x.State == "Pending")
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Cancelled").SetProperty(x => x.Reason, outcome.Reason)
                    .SetProperty(x => x.KeyboardCiphertext, (byte[]?)null)
                    .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
        }
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        if (TelegramExecutionFinalizer.Terminal.Contains(row.State)) bodies.Forget(row.Id);
        return true;
    }
}
