using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Infrastructure.Persistence.Configurations.Chats;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Family.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramConversationMemory(DomusMindDbContext db, TimeProvider clock, IHouseholdReader household, TelegramMemberHistory? history = null)
{
    internal const int RecentLimit = 100;
    private const int HistoryLimit = 6;
    private const int HistoryCharacters = 6000;
    private const int RecentCharacters = 12000;
    internal async Task<TelegramMemoryNotice?> AnnounceAsync(TelegramExecutionRecord execution, ITelegramMessages messages, CancellationToken ct)
    {
        var children = await ChildrenAsync(execution, ct);
        var notice = await db.Set<TelegramMemoryNotice>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.PairingId == execution.PairingId && x.Generation == execution.PairingGeneration, ct);
        if (notice?.MessageId == 0 || notice?.DisclosedChildren?.SequenceEqual(children) == true) return null;
        var language = (await household.GetSettingsAsync(execution.FamilyId, ct))?.PrimaryLanguageCode;
        // Reserve before sending. A lost acknowledgement or a crash cannot authorize storage or a second send.
        var claimed = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO telegram_memory_notices (pairing_id, generation, message_id, "DisclosedChildren")
            VALUES ({execution.PairingId}, {execution.PairingGeneration}, 0, {children})
            ON CONFLICT (pairing_id) DO UPDATE SET generation = EXCLUDED.generation, message_id = 0, "DisclosedChildren" = EXCLUDED."DisclosedChildren"
            WHERE telegram_memory_notices.generation < EXCLUDED.generation
                OR telegram_memory_notices.generation = EXCLUDED.generation AND telegram_memory_notices.message_id > 0
                    AND telegram_memory_notices."DisclosedChildren" IS DISTINCT FROM {children}
            """, ct);
        if (claimed == 0) return null;
        var result = await messages.SendPlainAsync(execution.ChatId, TelegramConversationText.In(language).RetentionNotice, null, ct);
        if (result.Outcome == "Rejected")
            await db.Set<TelegramMemoryNotice>().Where(x => x.PairingId == execution.PairingId
                && x.Generation == execution.PairingGeneration && x.MessageId == 0).ExecuteDeleteAsync(ct);
        return result.Outcome == "Confirmed" && result.MessageId is > 0
            ? new TelegramMemoryNotice
            {
                PairingId = execution.PairingId, Generation = execution.PairingGeneration,
                MessageId = result.MessageId.Value, DisclosedChildren = children,
            }
            : null;
    }

    private async Task<Guid[]> ChildrenAsync(TelegramExecutionRecord execution, CancellationToken ct)
    {
        var ids = await db.Set<TelegramPairingRecord>().Where(x => x.Id == execution.PairingId)
            .Select(x => x.AttestedBindingIdsJson).SingleAsync(ct);
        var roster = System.Text.Json.JsonSerializer.Deserialize<Guid[]>(ids) ?? [];
        var members = await household.GetMembersAsync(execution.FamilyId, ct);
        var children = members?.Where(x => x.Role == "Child").Select(x => x.Id).ToArray() ?? [];
        return await db.Set<TelegramIdentityBindingRecord>().Where(x => x.PairingId == execution.PairingId
            && roster.Contains(x.Id) && children.Contains(x.PersonId) && x.RevokedAtUtc == null)
            .OrderBy(x => x.Id).Select(x => x.Id).ToArrayAsync(ct);
    }

    // Runs inside the receiver's offset transaction. The pairing lock serializes with pause/revocation.
    internal async Task CaptureAsync(long botId, long epoch, TelegramOriginalText message,
        TelegramExecutionRecord? execution, TelegramMemoryNotice? announced, CancellationToken ct)
    {
        if (message.Nonce is not null || string.IsNullOrWhiteSpace(message.Text)) return;
        var pairing = await db.Set<TelegramPairingRecord>().FromSqlInterpolated($"""
            SELECT * FROM telegram_pairings WHERE bot_id = {botId} AND chat_id = {message.ChatId}
                AND state = 'Verified' AND evidence_epoch = {epoch} FOR UPDATE
            """).AsNoTracking().SingleOrDefaultAsync(ct);
        if (pairing is null) return;
        // Check only the disclosure authority. Ordinary text must not open the household directory.
        var roster = System.Text.Json.JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson) ?? [];
        var children = await db.Database.SqlQuery<Guid>($"""
            SELECT b.id AS "Value" FROM telegram_identity_bindings b
            JOIN family.family_members m ON m.id = b.person_id AND m.family_id = b.family_id
            WHERE b.pairing_id = {pairing.Id} AND b.id = ANY({roster}) AND b.revoked_at_utc IS NULL
                AND m.role = 'Child'
            ORDER BY b.id FOR SHARE OF m
            """).ToArrayAsync(ct);
        var notice = await db.Set<TelegramMemoryNotice>().FromSqlInterpolated($"""
            SELECT * FROM telegram_memory_notices WHERE pairing_id = {pairing.Id}
                AND generation = {pairing.Generation} FOR SHARE
            """).AsNoTracking().SingleOrDefaultAsync(ct);
        if (announced is not null && execution?.PairingId == pairing.Id && execution.PairingGeneration == pairing.Generation)
        {
            if (notice?.MessageId != 0) return;
            await db.Set<TelegramMemoryNotice>().Where(x => x.PairingId == pairing.Id).ExecuteDeleteAsync(ct);
            // The role-change trigger can invalidate an in-flight reservation before its acknowledgement is applied.
            if (notice.DisclosedChildren?.SequenceEqual(announced.DisclosedChildren!) != true
                || !children.SequenceEqual(announced.DisclosedChildren!)) return;
            notice = announced;
            db.Add(notice);
        }
        if (notice?.DisclosedChildren is null || notice.MessageId <= 0) return;
        if (!notice.DisclosedChildren.SequenceEqual(children)) return;
        if (execution is { BindingId: { } binding } && execution.PairingId == pairing.Id && execution.PairingGeneration == pairing.Generation)
            db.Add(new TelegramConversationTurn
            {
                DisclosedChildren = notice.DisclosedChildren,
                FamilyId = pairing.FamilyId, BotId = pairing.BotId, ChatId = pairing.ChatId,
                AuthorPersonId = await db.Set<TelegramIdentityBindingRecord>()
                    .Where(x => x.PairingId == pairing.Id && x.Id == binding && x.Revision == execution.BindingRevision)
                    .Select(x => (Guid?)x.PersonId).SingleOrDefaultAsync(ct),
                ExecutionId = execution.Id, PairingId = pairing.Id, Generation = pairing.Generation,
                BindingId = binding, BindingRevision = execution.BindingRevision, MessageId = message.MessageId,
                SentAtUtc = message.SentAtUtc, Request = message.Text, RepliedToBotMessageId = message.ReplyToBotMessageId,
            });
        if (message.MessageId > notice.MessageId)
            await AddRecentAsync(pairing.Id, pairing.Generation, message.MessageId, message.SenderId, message.SentAtUtc, message.Text, ct);
    }

    internal Task<bool> HasRequestAsync(TelegramExecutionRecord row, CancellationToken ct) =>
        db.Set<TelegramConversationTurn>().AnyAsync(x => x.ExecutionId == row.Id
            && x.PairingId == row.PairingId && x.Generation == row.PairingGeneration, ct);

    internal async Task RecordAnswerAsync(TelegramExecutionRecord execution, long messageId, string text, bool proposal, CancellationToken ct)
    {
        var origin = await TurnOriginAsync(execution.Id, ct);
        var turn = await db.Set<TelegramConversationTurn>().SingleOrDefaultAsync(x => x.ExecutionId == origin
            && x.PairingId == execution.PairingId && x.Generation == execution.PairingGeneration
            && x.BindingId == execution.BindingId && x.BindingRevision == execution.BindingRevision, ct);
        if (turn is null) return;
        // A confirmed Telegram send can race with a roster change. Only record under the original audience.
        var current = await db.Set<TelegramPairingRecord>().FromSqlInterpolated($"""
            SELECT * FROM telegram_pairings WHERE id = {turn.PairingId}
                AND state = 'Verified' AND generation = {turn.Generation} FOR UPDATE
            """).AsNoTracking().SingleOrDefaultAsync(ct);
        if (current is null || !await db.Set<TelegramConversationTurn>().AnyAsync(x => x.ExecutionId == origin, ct)) return;
        turn.Answer = turn.Answer is null ? text : turn.Answer + "\n" + text;
        if (origin == execution.Id) turn.Proposal = proposal;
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

    internal async Task ClearAsync(long botId, long chatId, bool botLeft, long[]? changedMembers, CancellationToken ct)
    {
        var pairings = db.Set<TelegramPairingRecord>().Where(x => x.BotId == botId && x.ChatId == chatId);
        // An observed departure or re-entry ends continuity even when the same binding is re-attested.
        var affected = db.Set<TelegramIdentityBindingRecord>().Where(x => pairings.Any(p => p.Id == x.PairingId));
        if (!botLeft && changedMembers is not null)
            affected = affected.Where(x => changedMembers.Contains(x.TelegramUserId));
        await affected.ExecuteUpdateAsync(set => set
            .SetProperty(x => x.HistoryStartGeneration, (long?)TelegramIdentityBindingRecord.PendingEntry)
            .SetProperty(x => x.AllowEarlierOwnTurns, false), ct);
        if (botLeft)
        {
            var removed = await db.Set<TelegramConversationTurn>().Where(x => x.BotId == botId && x.ChatId == chatId)
                .Select(x => x.PairingId).Union(pairings.Select(x => x.Id)).ToListAsync(ct);
            foreach (var id in removed)
                await (history ?? throw new InvalidOperationException("Removal ledger required.")).EraseAsync(id, ct);
        }
        else
            await db.Set<TelegramRecentMessage>().Where(x => pairings.Any(p => p.Id == x.PairingId)).ExecuteDeleteAsync(ct);
        await db.Set<TelegramMemoryNotice>().Where(x => pairings.Any(p => p.Id == x.PairingId)).ExecuteDeleteAsync(ct);

    }

    // A reply has its own turn. Buttons follow the offer chain back to the request.
    private async Task<Guid> TurnOriginAsync(Guid id, CancellationToken ct)
    {
        for (var step = 0; step < 4; step++)
        {
            if (await db.Set<TelegramConversationTurn>().AnyAsync(x => x.ExecutionId == id, ct)) break;
            var parent = await db.Set<TelegramExecutionRecord>().Where(x => x.Id == id)
                .Select(x => x.FamilyPromptId).SingleOrDefaultAsync(ct);
            if (parent is null) break;
            id = parent.Value;
        }
        return id;
    }

    internal sealed record Exchange(IReadOnlyList<TelegramPlanningTurn> Turns, bool GroupMessagesSinceExchange);

    internal async Task<Exchange> HistoryAsync(TelegramExecutionRecord row, CancellationToken ct)
    {
        var reply = await db.Set<TelegramConversationTurn>().Where(x => x.ExecutionId == row.Id)
            .Select(x => x.RepliedToBotMessageId).SingleOrDefaultAsync(ct);
        var prompt = row.FamilyPromptId;
        var addressed = prompt.HasValue ? await TurnOriginAsync(prompt.Value, ct) : (Guid?)null;
        var eligible = db.Set<TelegramConversationTurn>().AsNoTracking().Where(x => x.PairingId == row.PairingId
            && x.Generation == row.PairingGeneration && x.BindingId == row.BindingId && x.BindingRevision == row.BindingRevision
            && x.MessageId < row.ReplyToMessageId && x.Answer != null);
        if (addressed is null && reply.HasValue)
            addressed = await eligible.Where(x => db.Set<TelegramDeliveryPartRecord>()
                .Any(part => part.ExecutionId == x.ExecutionId && part.MessageId == reply && part.State == "Confirmed"))
                .Select(x => (Guid?)x.ExecutionId).SingleOrDefaultAsync(ct);
        var turns = await eligible.OrderByDescending(x => x.ExecutionId == addressed).ThenByDescending(x => x.MessageId)
            .Take(HistoryLimit).ToListAsync(ct);
        var ids = turns.Where(x => x.Proposal).Select(x => x.ExecutionId).ToList();
        if (prompt is { } id) ids.Add(id);
        var now = clock.GetUtcNow().UtcDateTime;
        var offers = await db.Set<TelegramShoppingProposal>().Where(x => ids.Contains(x.OriginExecutionId)
            && x.PairingId == row.PairingId && x.BindingId == row.BindingId && x.IsFamilyAction)
            .Select(x => new
            {
                x.OriginExecutionId,
                Open = x.StreamEpoch == row.StreamEpoch && x.DecisionExecutionId == null && x.ExpiresAtUtc > now && x.Ciphertext != null,
                ConfirmedPlan = x.CreatedPlanId != null || x.ChangedPlanId != null,
            }).ToDictionaryAsync(x => x.OriginExecutionId, ct);
        var budget = HistoryCharacters;
        var result = new List<TelegramPlanningTurn>();
        foreach (var turn in turns.OrderBy(x => x.MessageId))
        {
            if (budget <= 0) break;
            var request = Clip(turn.Request, Math.Min(500, budget));
            var answer = Clip(turn.Answer!, Math.Min(500, budget - request.Length));
            budget -= request.Length + answer.Length;
            var reference = turn.ExecutionId == addressed ? prompt ?? turn.ExecutionId : turn.ExecutionId;
            var known = offers.GetValueOrDefault(reference);
            var offerState = known is not null ? known.Open ? "open" : known.ConfirmedPlan ? "confirmed" : "closed"
                : turn.Proposal ? "historical" : null;
            result.Add(new(turn.SentAtUtc, request, answer, offerState, turn.ExecutionId == addressed,
                known?.Open == true ? reference : null));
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
