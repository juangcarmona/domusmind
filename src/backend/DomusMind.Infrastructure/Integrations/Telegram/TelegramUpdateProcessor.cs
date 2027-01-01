using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramUpdateProcessor(DomusMindDbContext db, TelegramStreamStore streams,
    TelegramInvocationAdmission admission, TelegramIdentityObservationPolicy observations, ITelegramTransientBodies bodies,
    TimeProvider clock, TelegramDocumentImports? imports = null, ITelegramMessages? messages = null,
    TelegramReceiverRecovery? recovery = null, ITelegramSetupHints? hints = null, TelegramConversationMemory? memory = null)
{
    public async Task<long> ProcessAsync(TelegramBotIdentity bot, Guid owner, long epoch,
        IReadOnlyList<TelegramIngressUpdate> batch, CancellationToken ct)
    {
        if (batch.Count > 100) throw new TelegramTransportUnavailableException();
        var ordered = batch.OrderBy(x => x.Id).ToArray();
        if (ordered.Any(x => x.Id < 0 || x.Id == long.MaxValue)
            || ordered.Select(x => x.Id).Distinct().Count() != ordered.Length) throw new TelegramTransportUnavailableException();
        long startingOffset;
        // Drain every observed membership invalidation before any audience decision, regardless of batch order.
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var stream = await streams.LockAsync(bot.Id, ct);
            RequireOwner(stream, owner, epoch);
            startingOffset = stream.NextOffset;
            foreach (var item in ordered.Where(x => x.Id >= startingOffset))
            {
                var changedChat = item.ChangedChat;
                if (changedChat is { } group) hints?.ObserveGroup(group);
                if (changedChat is not null)
                {
                    await db.Set<TelegramPairingRecord>().Where(x => x.BotId == bot.Id && x.ChatId == changedChat && x.State != "Revoked")
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Paused")
                            .SetProperty(x => x.Reason, "membership_changed")
                            .SetProperty(x => x.Generation, x => x.Generation + 1)
                            .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
                    if (memory is not null) await memory.ClearAsync(bot.Id, changedChat.Value, item.BotLeft, item.ChangedMembers, ct);
                }
            }
            stream.LastPollAtUtc = clock.GetUtcNow().UtcDateTime; stream.IsContinuous = true; stream.Fault = null;
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        }
        await AcknowledgeCallbacksAsync(ordered, startingOffset, ct);
        // After the final retained batch's membership invalidations, renew audience
        // evidence before admitting its fresh mentions. The first question after
        // reconnection must not be silently consumed while the group is dormant.
        if (ordered.Length < 100 && recovery is not null && ordered.Any(item =>
            item.Message?.IsMention == true || item.Message?.ReplyToBotMessageId is not null
                || item.Callback is not null || item.Pdf is not null))
            await recovery.RevalidateAsync(bot.Id, owner, epoch, ct);
        foreach (var item in ordered)
        {
            var current = await db.Set<TelegramStreamRecord>().AsNoTracking().SingleAsync(x => x.BotId == bot.Id, ct);
            RequireOwner(current, owner, epoch);
            if (item.Id < current.NextOffset) continue;
            var message = item.Message;
            var now = clock.GetUtcNow().UtcDateTime;
            if (item.Callback is { } callback) message = callback.ToOriginal(now);
            if (message is not null && (message.SentAtUtc < current.TimeFloorUtc
                || message.SentAtUtc < now.AddMinutes(-30) || message.SentAtUtc > now.AddSeconds(30))) message = null;
            TelegramExecutionRecord? execution = null;
            if (message is { Nonce: null } && (message.IsMention || message.ReplyToBotMessageId is not null))
                execution = await admission.EvaluateAsync(message, bot.Id, item.Id, epoch, ct);
            var proof = message?.Nonce is not null ? await observations.PrepareAsync(new ObserveTelegramIdentityCommand(
                bot.Id, message.ChatId, message.SenderId, item.Id, message.Nonce, true, false, false, false), ct) : null;
            var notice = memory is not null && messages is not null && execution is not null
                && item.Message is { HelpTopic: null }
                ? await memory.AnnounceAsync(execution, messages, ct) : null;
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var stream = await streams.LockAsync(bot.Id, ct);
            RequireOwner(stream, owner, epoch);
            if (item.Id < stream.NextOffset) continue;
            if (proof is not null) await observations.CommitAsync(proof, ct);
            TelegramDocumentImportRecord? import = null;
            if (imports is not null && item.Pdf is { } pdf && pdf.SentAtUtc >= stream.TimeFloorUtc)
                import = await imports.AdmitAsync(pdf, bot.Id, item.Id, owner, epoch, ct);
            if (import is null && execution is not null && await admission.IsCurrentAsync(execution, ct)
                && !await db.Set<TelegramExecutionRecord>().AnyAsync(x => x.BotId == bot.Id && x.UpdateId == item.Id, ct))
            {
                execution.ProcessOwnerId = owner; execution.SourceSentAtUtc = message!.SentAtUtc;
                var input = message!.HelpTopic?.ToString() ?? message.Text;
                execution.InputCiphertext = bodies.Protect(execution.Id, "input", input, execution.BodyExpiresAtUtc);
                db.Set<TelegramExecutionRecord>().Add(execution);
            }
            if (memory is not null && (item.OrdinaryText ?? (item.Callback is null ? message : null)) is { } retained
                && retained.SentAtUtc >= stream.TimeFloorUtc)
                await memory.CaptureAsync(bot.Id, epoch, retained,
                    execution is not null && db.Entry(execution).State == EntityState.Added ? execution : null, notice, ct);
            stream.NextOffset = item.Id + 1;
            RequireOwner(stream, owner, epoch);
            try { await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); }
            catch
            {
                if (execution is not null) bodies.Forget(execution.Id);
                if (import is not null) imports!.Forget(import);
                throw;
            }
        }
        return await db.Set<TelegramStreamRecord>().AsNoTracking().Where(x => x.BotId == bot.Id)
            .Select(x => x.NextOffset).SingleAsync(ct);
    }

    private async Task AcknowledgeCallbacksAsync(TelegramIngressUpdate[] ordered, long offset, CancellationToken ct)
    {
        if (messages is null || !ordered.Any(x => x.Id >= offset && x.Callback is not null)) return;
        // Clear the client spinner ahead of audience lookups. The acknowledgement carries no grant or result.
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(TimeSpan.FromSeconds(1));
        try
        {
            await Parallel.ForEachAsync(ordered.Where(x => x.Id >= offset && x.Callback is not null),
                new ParallelOptions { CancellationToken = budget.Token, MaxDegreeOfParallelism = 4 },
                async (item, token) =>
                {
                    try { await messages.AnswerCallbackAsync(item.Callback!.Id, token); }
                    catch (Exception error) when (error is TelegramTransportUnavailableException or TelegramConsumerConflictException) { }
                });
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
    }

    private void RequireOwner(TelegramStreamRecord stream, Guid owner, long epoch)
    {
        if (!streams.Owns(stream, owner, epoch)) throw new TelegramLeaseLostException();
    }
}

public sealed class TelegramLeaseLostException() : Exception("Telegram receiver lease lost.");
