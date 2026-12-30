using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Infrastructure.Persistence.Configurations.Chats;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramConversationMemory(DomusMindDbContext db, TimeProvider clock)
{
    internal const int RecentLimit = 100;
    private const int HistoryLimit = 6;
    private const int HistoryCharacters = 6000;
    private const int RecentCharacters = 12000;
    internal const string Disclosure = """
        DomusMind conserva lo que se pide al bot y sus respuestas hasta que se borre la conversación. Solo lo pueden leer sus miembros desde que se incorporaron. Si participa un menor, los gestores pueden leer desde su incorporación.
        También conserva los últimos 100 mensajes de texto del grupo, incluso si no van dirigidos al bot. Se descartan los más antiguos y se vacían al entrar alguien. El agente puede consultarlos aquí cuando le falte contexto.
        El modelo local configurado recibe la petición y el contexto necesario. Telegram conserva su propia copia según su política. Para borrar allí un mensaje, usa Eliminar en Telegram.
        """;

    internal async Task<long?> AnnounceAsync(TelegramExecutionRecord execution, ITelegramMessages messages, CancellationToken ct)
    {
        if (await db.Set<TelegramMemoryNotice>().AnyAsync(x => x.PairingId == execution.PairingId && x.Generation == execution.PairingGeneration, ct)) return null;
        var result = await messages.SendPlainAsync(execution.ChatId, Disclosure, null, ct);
        return result.Outcome == "Confirmed" ? result.MessageId : null;
    }

    // Runs inside the receiver's offset transaction. The pairing lock serializes with pause/revocation.
    internal async Task CaptureAsync(long botId, long epoch, TelegramOriginalText message,
        TelegramExecutionRecord? execution, long? noticeId, CancellationToken ct)
    {
        if (message.Nonce is not null || string.IsNullOrWhiteSpace(message.Text)) return;
        var pairing = await db.Set<TelegramPairingRecord>().FromSqlInterpolated($"""
            SELECT * FROM telegram_pairings WHERE bot_id = {botId} AND chat_id = {message.ChatId}
                AND state = 'Verified' AND evidence_epoch = {epoch} FOR UPDATE
            """).AsNoTracking().SingleOrDefaultAsync(ct);
        if (pairing is null) return;
        var notice = await db.Set<TelegramMemoryNotice>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.PairingId == pairing.Id && x.Generation == pairing.Generation, ct);
        if (notice is null && noticeId is > 0 && execution?.PairingId == pairing.Id && execution.PairingGeneration == pairing.Generation)
        {
            await db.Set<TelegramMemoryNotice>().Where(x => x.PairingId == pairing.Id).ExecuteDeleteAsync(ct);
            notice = new() { PairingId = pairing.Id, Generation = pairing.Generation, MessageId = noticeId.Value };
            db.Add(notice);
        }
        if (notice is null) return;
        if (execution is { BindingId: { } binding } && execution.PairingId == pairing.Id && execution.PairingGeneration == pairing.Generation)
            db.Add(new TelegramConversationTurn
            {
                ExecutionId = execution.Id, PairingId = pairing.Id, Generation = pairing.Generation,
                BindingId = binding, BindingRevision = execution.BindingRevision, MessageId = message.MessageId,
                SentAtUtc = message.SentAtUtc, Request = message.Text, RepliedToBotMessageId = message.ReplyToBotMessageId,
            });
        if (message.MessageId > notice.MessageId)
            await AddRecentAsync(pairing.Id, pairing.Generation, message.MessageId, message.SenderId, message.SentAtUtc, message.Text, ct);
    }

    internal async Task RecordAnswerAsync(TelegramExecutionRecord execution, long messageId, string text, bool proposal, CancellationToken ct)
    {
        var origin = execution.FamilyPromptId ?? execution.Id;
        var turn = await db.Set<TelegramConversationTurn>().SingleOrDefaultAsync(x => x.ExecutionId == origin
            && x.PairingId == execution.PairingId && x.Generation == execution.PairingGeneration
            && x.BindingId == execution.BindingId && x.BindingRevision == execution.BindingRevision, ct);
        if (turn is null) return;
        // A confirmed Telegram send can race with a roster change. Only record under the original audience.
        var current = await db.Set<TelegramPairingRecord>().FromSqlInterpolated($"""
            SELECT * FROM telegram_pairings WHERE id = {turn.PairingId}
                AND state = 'Verified' AND generation = {turn.Generation} FOR UPDATE
            """).AsNoTracking().SingleOrDefaultAsync(ct);
        if (current is null) return;
        turn.Answer = turn.Answer is null ? text : turn.Answer + "\n" + text;
        if (execution.FamilyPromptId is null) turn.Proposal = proposal;
        await AddRecentAsync(turn.PairingId, turn.Generation, messageId, null, clock.GetUtcNow().UtcDateTime, text, ct);
    }

    private async Task AddRecentAsync(Guid pairing, long generation, long message, long? sender, DateTime sentAtUtc, string text, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO telegram_recent_messages (pairing_id, generation, message_id, sender_id, sent_at_utc, body)
            VALUES ({pairing}, {generation}, {message}, {sender}, {sentAtUtc}, {text})
            ON CONFLICT (pairing_id, message_id) DO NOTHING
            """, ct);
        var overflow = db.Set<TelegramRecentMessage>().Where(x => x.PairingId == pairing)
            .OrderByDescending(x => x.MessageId).Skip(RecentLimit).Select(x => x.MessageId);
        await db.Set<TelegramRecentMessage>().Where(x => x.PairingId == pairing && overflow.Contains(x.MessageId))
            .ExecuteDeleteAsync(ct);
    }

    internal async Task ClearAsync(long botId, long chatId, bool botLeft, CancellationToken ct)
    {
        var pairings = db.Set<TelegramPairingRecord>().Where(x => x.BotId == botId && x.ChatId == chatId);
        await db.Set<TelegramRecentMessage>().Where(x => pairings.Any(p => p.Id == x.PairingId)).ExecuteDeleteAsync(ct);
        await db.Set<TelegramMemoryNotice>().Where(x => pairings.Any(p => p.Id == x.PairingId)).ExecuteDeleteAsync(ct);
        if (botLeft) await db.Set<TelegramConversationTurn>().Where(x => pairings.Any(p => p.Id == x.PairingId)).ExecuteDeleteAsync(ct);
    }

    internal sealed record Exchange(IReadOnlyList<TelegramPlanningTurn> Turns, bool GroupMessagesSinceExchange);

    internal async Task<Exchange> HistoryAsync(TelegramExecutionRecord row, CancellationToken ct)
    {
        var reply = await db.Set<TelegramConversationTurn>().Where(x => x.ExecutionId == row.Id)
            .Select(x => x.RepliedToBotMessageId).SingleOrDefaultAsync(ct);
        var addressed = reply.HasValue ? db.Set<TelegramDeliveryPartRecord>()
            .Where(x => x.MessageId == reply && x.State == "Confirmed").Select(x => x.ExecutionId) : null;
        var eligible = db.Set<TelegramConversationTurn>().AsNoTracking().Where(x => x.PairingId == row.PairingId
            && x.Generation == row.PairingGeneration && x.BindingId == row.BindingId && x.BindingRevision == row.BindingRevision
            && x.MessageId < row.ReplyToMessageId && x.Answer != null);
        var turns = addressed is null
            ? await eligible.OrderByDescending(x => x.MessageId).Take(HistoryLimit).ToListAsync(ct)
            : await eligible.OrderByDescending(x => addressed.Contains(x.ExecutionId)).ThenByDescending(x => x.MessageId)
                .Take(HistoryLimit).ToListAsync(ct);
        var repliedTurn = addressed is null ? null : await eligible.Where(x => addressed.Contains(x.ExecutionId))
            .Select(x => (Guid?)x.ExecutionId).SingleOrDefaultAsync(ct);
        var ids = turns.Where(x => x.Proposal).Select(x => x.ExecutionId).ToArray();
        var now = clock.GetUtcNow().UtcDateTime;
        var offers = await db.Set<TelegramShoppingProposal>().Where(x => ids.Contains(x.OriginExecutionId)
            && x.PairingId == row.PairingId && x.BindingId == row.BindingId && x.IsFamilyAction)
            .Select(x => new
            {
                x.OriginExecutionId,
                Open = x.StreamEpoch == row.StreamEpoch && x.DecisionExecutionId == null && x.ExpiresAtUtc > now && x.Ciphertext != null,
                ConfirmedPlan = x.CreatedPlanId != null,
            }).ToDictionaryAsync(x => x.OriginExecutionId, ct);
        var budget = HistoryCharacters;
        var result = new List<TelegramPlanningTurn>();
        foreach (var turn in turns.OrderBy(x => x.MessageId))
        {
            if (budget <= 0) break;
            var request = Clip(turn.Request, Math.Min(500, budget));
            var answer = Clip(turn.Answer!, Math.Min(500, budget - request.Length));
            budget -= request.Length + answer.Length;
            var known = offers.GetValueOrDefault(turn.ExecutionId);
            var offerState = known is not null ? known.Open ? "open" : known.ConfirmedPlan ? "confirmed" : "closed"
                : turn.Proposal ? "historical" : null;
            result.Add(new(turn.SentAtUtc, request, answer, offerState, turn.ExecutionId == repliedTurn,
                known?.Open == true ? turn.ExecutionId : null));
        }
        // This cue lets a reference to the ongoing group discussion take precedence over a completed exchange.
        var latestExchange = turns.Count == 0 ? 0 : turns.Max(turn => turn.MessageId);
        var groupMessagesSinceExchange = await db.Set<TelegramRecentMessage>().AnyAsync(x =>
            x.PairingId == row.PairingId && x.Generation == row.PairingGeneration && x.SenderId != null
            && x.MessageId > latestExchange && x.MessageId < row.ReplyToMessageId, ct);
        return new(result, groupMessagesSinceExchange);
    }

    internal async Task<IReadOnlyList<TelegramRecentLine>> RecentAsync(TelegramExecutionRecord row, long? requester, CancellationToken ct, int limit = RecentLimit)
    {
        var messages = await db.Set<TelegramRecentMessage>().AsNoTracking().Where(x => x.PairingId == row.PairingId
            && x.Generation == row.PairingGeneration && x.MessageId < row.ReplyToMessageId)
            .OrderByDescending(x => x.MessageId).Take(limit).ToListAsync(ct);
        var perMessage = Math.Min(500, RecentCharacters / Math.Max(1, messages.Count));
        var authors = new Dictionary<long, int>();
        var result = new List<TelegramRecentLine>();
        foreach (var message in messages.AsEnumerable().Reverse())
        {
            var speaker = "agent";
            if (message.SenderId is { } sender)
            {
                if (sender == requester) speaker = "requester";
                else
                {
                    if (!authors.TryGetValue(sender, out var author)) authors.Add(sender, author = authors.Count + 1);
                    speaker = $"member {author}";
                }
            }
            result.Add(new(speaker, message.SentAtUtc, Clip(message.Body, perMessage)));
        }
        return result;
    }

    private static string Clip(string text, int length) => text.Length <= length ? text
        : text[..(length > 0 && char.IsHighSurrogate(text[length - 1]) ? length - 1 : length)];
}

internal sealed record TelegramRecentLine(string Speaker, DateTime SentAtUtc, string Text);
