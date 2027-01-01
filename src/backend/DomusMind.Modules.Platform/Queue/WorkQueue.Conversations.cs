using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Requests;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Queue;

internal sealed partial class WorkQueue
{
    internal const int ConversationPageSize = 100;

    internal async Task<bool> MarkListAnswerReadAsync(WorkItem item, CancellationToken ct)
    {
        await ReadyAsync(ct);
        await using var command = Command("""
            UPDATE platform.work_items SET outcome = outcome || '{"listAnswerRead":true}'::jsonb
            WHERE id = @id AND status = 'completed' AND cancelled_at IS NULL AND outcome - 'listAnswerRead' = @outcome
            """, P("id", item.Id.Value), Json("outcome", item.Outcome!));
        return await command.ExecuteNonQueryAsync(ct) == 1;
    }

    private IQueryable<WorkItem> ConversationItems(Guid household, Guid owner, Guid conversation, bool? disclosedChild)
    {
        const string childAudience = """{"disclosedChildConversation":true}""";
        var scope = System.Text.Json.JsonSerializer.Serialize(new { familyId = household, conversationId = conversation });
        var items = db.WorkItems.AsNoTracking().Where(item => item.Depth == 0 &&
            item.Kind == AgentRequestPayload.Kind && item.Requester == owner && EF.Functions.JsonContains(item.Payload, scope));
        return disclosedChild switch
        {
            true => items.Where(item => EF.Functions.JsonContains(item.Payload, childAudience)),
            false => items.Where(item => !EF.Functions.JsonContains(item.Payload, childAudience)),
            null => items,
        };
    }

    internal Task<WorkItem?> PendingPlanAsync(Guid household, Guid owner, Guid conversation, Guid? reference, CancellationToken ct)
    {
        var pending = ConversationItems(household, owner, conversation, null)
            .Where(item => item.Status == WorkStatus.Completed && item.CancelledAt == null && item.Outcome != null
                && EF.Functions.JsonContains(item.Outcome, """{"plan":{"view":{"canConfirm":true}}}"""));
        if (reference is { } id)
        {
            var key = new WorkItemId(id);
            return pending.SingleOrDefaultAsync(item => item.Id == key, ct);
        }
        return pending.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id).FirstOrDefaultAsync(ct);
    }

    internal Task<string?> CurrentShoppingAsync(Guid household, Guid owner, Guid conversation, CancellationToken ct) =>
        ConversationItems(household, owner, conversation, false)
            .Where(item => item.Status == WorkStatus.Completed && item.Outcome != null
                && EF.Functions.JsonContains(item.Outcome, """{"shopping":{"applied":true}}"""))
            .OrderByDescending(item => item.UpdatedAt).ThenByDescending(item => item.Id)
            .Select(item => item.Outcome).FirstOrDefaultAsync(ct);

    internal Task<bool> HasConversationAsync(Guid household, Guid owner, Guid conversation, CancellationToken ct, bool? disclosedChild = null) =>
        ConversationItems(household, owner, conversation, disclosedChild).AnyAsync(ct);

    internal Task<List<WorkItem>> ReadConversationAsync(Guid household, Guid owner, Guid conversation, int offset, CancellationToken ct, bool? disclosedChild = null) =>
        ConversationItems(household, owner, conversation, disclosedChild).OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
            .Skip(offset).Take(ConversationPageSize + 1).ToListAsync(ct);

    internal async Task<string[]> ReadEarlierQuestionsAsync(Guid household, Guid owner, Guid conversation, WorkItemId current, CancellationToken ct)
    {
        await ReadyAsync(ct);
        await using var command = Command("""
            SELECT left(old.payload->>'text', 800)
            FROM platform.work_items old
            JOIN platform.work_items current ON current.id = @current
            WHERE old.kind = @kind AND old.depth = 0 AND old.status = 'completed' AND old.cancelled_at IS NULL
                AND old.requester = @owner AND old.payload->>'familyId' = @family
                AND old.payload->>'conversationId' = @conversation
                AND (old.created_at, old.id) < (current.created_at, current.id)
            ORDER BY old.created_at DESC, old.id DESC
            LIMIT 5
            """, P("kind", AgentRequestPayload.Kind), P("owner", owner), P("family", household.ToString("D")),
            P("conversation", conversation.ToString("D")), P("current", current.Value));
        await using var reader = await command.ExecuteReaderAsync(ct);
        var questions = new List<string>();
        while (await reader.ReadAsync(ct))
            questions.Add(reader.GetString(0));
        questions.Reverse();
        return [.. questions];
    }

    internal async Task<Dictionary<WorkItemId, AgentContribution[]>> ReadConversationContributionsAsync(WorkItemId[] roots, CancellationToken ct)
    {
        var parts = await (
            from contribution in db.WorkContributions.AsNoTracking()
            join item in db.WorkItems.AsNoTracking() on contribution.ChildId equals item.Id
            where roots.Contains(contribution.RootId)
            orderby contribution.Ordinal
            select new { contribution.RootId, contribution.Agent, contribution.Part, item.Status }).ToListAsync(ct);
        return parts.GroupBy(part => part.RootId)
            .ToDictionary(group => group.Key, group => group.Select(part => new AgentContribution(part.Agent, part.Part, part.Status)).ToArray());
    }

    internal async Task<IReadOnlyList<AgentConversationSummary>> ListConversationsAsync(Guid household, Guid owner, int offset, CancellationToken ct, bool onlyDisclosedChild = false)
    {
        await ReadyAsync(ct);
        await using var command = Command("""
            SELECT conversation_id, title, updated_at
            FROM (
                SELECT (payload->>'conversationId')::uuid AS conversation_id,
                       first_value(left(btrim(payload->>'text'), 80)) OVER chronology AS title,
                       max(updated_at) OVER (PARTITION BY payload->>'conversationId') AS updated_at,
                       row_number() OVER chronology AS position
                FROM platform.work_items
                WHERE kind = @kind AND depth = 0 AND requester = @owner
                    AND payload->>'familyId' = @family AND payload->>'conversationId' IS NOT NULL
                    AND (NOT @childOnly OR payload @> '{"disclosedChildConversation":true}'::jsonb)
                WINDOW chronology AS (PARTITION BY payload->>'conversationId' ORDER BY created_at, id)
            ) conversations
            WHERE position = 1
            ORDER BY updated_at DESC, conversation_id
            OFFSET @offset LIMIT @size
            """, P("kind", AgentRequestPayload.Kind), P("owner", owner), P("family", household.ToString("D")),
            P("offset", offset), P("size", ConversationPageSize), P("childOnly", onlyDisclosedChild));
        await using var reader = await command.ExecuteReaderAsync(ct);
        var results = new List<AgentConversationSummary>();
        while (await reader.ReadAsync(ct))
            results.Add(new AgentConversationSummary(reader.GetGuid(0), reader.GetString(1), reader.GetFieldValue<DateTimeOffset>(2)));
        return results;
    }
}
