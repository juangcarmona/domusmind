using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramKeyboardRetirement(DomusMindDbContext db, TelegramStreamStore streams,
    TelegramProcessIdentity process, ITelegramMessages messages, TimeProvider clock)
{
    public async Task RetireOneAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var candidate = await (from part in db.Set<TelegramDeliveryPartRecord>().AsNoTracking()
            join execution in db.Set<TelegramExecutionRecord>() on part.ExecutionId equals execution.Id
            join stream in db.Set<TelegramStreamRecord>() on execution.BotId equals stream.BotId
            where part.State == "Confirmed" && part.MessageId != null
                && part.KeyboardRetirementAttemptedAtUtc == null
                && (part.KeyboardExpiresAtUtc != null && db.Set<TelegramShoppingProposal>().Any(offer => offer.OriginExecutionId == execution.Id
                        && (part.KeyboardExpiresAtUtc <= now || offer.DecisionExecutionId != null || execution.StreamEpoch != stream.Epoch))
                    || db.Set<TelegramShoppingProposal>().Any(change => change.DecisionExecutionId == execution.Id && change.UndoExecutionId != null))
                && stream.OwnerId == process.Id && stream.LeaseExpiresAtUtc > now
            orderby part.KeyboardExpiresAtUtc, part.ExecutionId
            select new { part.ExecutionId, part.Index, execution.ChatId, execution.BotId, stream.Epoch, MessageId = part.MessageId!.Value })
            .FirstOrDefaultAsync(ct);
        if (candidate is null) return;

        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var stream = await streams.LockAsync(candidate.BotId, ct);
            if (!streams.Owns(stream, process.Id, candidate.Epoch)) return;
            if (await db.Set<TelegramDeliveryPartRecord>().Where(part => part.ExecutionId == candidate.ExecutionId
                    && part.Index == candidate.Index && part.KeyboardRetirementAttemptedAtUtc == null)
                .ExecuteUpdateAsync(set => set.SetProperty(part => part.KeyboardRetirementAttemptedAtUtc, now), ct) != 1) return;
            await tx.CommitAsync(ct);
        }

        // Retirement changes presentation only. Claim the attempt before crossing the network.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        try { await messages.RemoveButtonsAsync(candidate.ChatId, candidate.MessageId, timeout.Token); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
        catch (Exception error) when (error is TelegramTransportUnavailableException or TelegramConsumerConflictException) { }
    }
}
