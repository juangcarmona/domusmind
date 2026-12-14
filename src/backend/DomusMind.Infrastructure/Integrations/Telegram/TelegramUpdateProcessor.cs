using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramUpdateProcessor(DomusMindDbContext db, TelegramStreamStore streams,
    TelegramInvocationAdmission admission, ICommandDispatcher commands, ITelegramTransientBodies bodies,
    TimeProvider clock)
{
    public async Task<long> ProcessAsync(TelegramBotIdentity bot, Guid owner, long epoch,
        IReadOnlyList<JsonElement> batch, CancellationToken ct)
    {
        if (batch.Count > 100) throw new TelegramTransportUnavailableException();
        var ordered = batch.Select(x => (Id: TelegramMentionFilter.UpdateId(x), Update: x)).OrderBy(x => x.Id).ToArray();
        if (ordered.Select(x => x.Id).Distinct().Count() != ordered.Length) throw new TelegramTransportUnavailableException();
        // Drain every observed membership invalidation before any audience decision, regardless of batch order.
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var stream = await streams.LockAsync(bot.Id, ct);
            RequireOwner(stream, owner, epoch);
            foreach (var item in ordered.Where(x => x.Id >= stream.NextOffset))
            {
                var changedChat = TelegramMentionFilter.ChangedChat(item.Update);
                if ((item.Update.TryGetProperty("chat_member", out _) || item.Update.TryGetProperty("my_chat_member", out _))
                    && changedChat is null) throw new TelegramTransportUnavailableException();
                if (changedChat is not null)
                    await db.Set<TelegramPairingRecord>().Where(x => x.BotId == bot.Id && x.ChatId == changedChat && x.State != "Revoked")
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Paused")
                            .SetProperty(x => x.Reason, "membership_changed")
                            .SetProperty(x => x.Generation, x => x.Generation + 1)
                            .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
            }
            stream.LastPollAtUtc = clock.GetUtcNow().UtcDateTime; stream.IsContinuous = true; stream.Fault = null;
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        }
        foreach (var item in ordered)
        {
            var current = await db.Set<TelegramStreamRecord>().AsNoTracking().SingleAsync(x => x.BotId == bot.Id, ct);
            RequireOwner(current, owner, epoch);
            if (item.Id < current.NextOffset) continue;
            var message = TelegramMentionFilter.Read(item.Update, bot);
            var now = clock.GetUtcNow().UtcDateTime;
            if (message is not null && (message.SentAtUtc < current.TimeFloorUtc
                || message.SentAtUtc < now.AddMinutes(-30) || message.SentAtUtc > now.AddSeconds(30))) message = null;
            TelegramExecutionRecord? execution = null;
            if (message is { Nonce: null, IsMention: true })
                execution = await admission.EvaluateAsync(message, bot.Id, item.Id, epoch, ct);
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var stream = await streams.LockAsync(bot.Id, ct);
            RequireOwner(stream, owner, epoch);
            if (item.Id < stream.NextOffset) continue;
            if (message?.Nonce is not null)
                await commands.Dispatch(new ObserveTelegramIdentityCommand(bot.Id, message.ChatId, message.SenderId,
                    item.Id, message.Nonce, true, false, false, false), ct);
            if (execution is not null && await admission.IsCurrentAsync(execution, ct)
                && !await db.Set<TelegramExecutionRecord>().AnyAsync(x => x.BotId == bot.Id && x.UpdateId == item.Id, ct))
            {
                execution.InputCiphertext = bodies.Protect(execution.Id, "input", message!.Text, execution.BodyExpiresAtUtc);
                db.Set<TelegramExecutionRecord>().Add(execution);
            }
            stream.NextOffset = item.Id + 1;
            RequireOwner(stream, owner, epoch);
            try { await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); }
            catch { if (execution is not null) bodies.Forget(execution.Id); throw; }
        }
        return await db.Set<TelegramStreamRecord>().AsNoTracking().Where(x => x.BotId == bot.Id)
            .Select(x => x.NextOffset).SingleAsync(ct);
    }

    private void RequireOwner(TelegramStreamRecord stream, Guid owner, long epoch)
    {
        if (!streams.Owns(stream, owner, epoch)) throw new TelegramLeaseLostException();
    }
}

public sealed class TelegramLeaseLostException() : Exception("Telegram receiver lease lost.");
