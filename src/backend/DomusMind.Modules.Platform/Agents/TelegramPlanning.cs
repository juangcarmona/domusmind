using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Agents;

// Telegram already persists the original and the actor-bound clarification and confirmation.
// This bounded inference keeps only the lease and opaque turn reference in the work queue.
internal sealed class TelegramPlanningTurns
{
    internal sealed record Turn(TelegramFamilyActionInput Input, Guid UserId, string Data,
        TaskCompletionSource<string> Completion);

    internal ConcurrentDictionary<Guid, Turn> Pending { get; } = new();
    internal Turn? Find(string payload)
    {
        using var document = JsonDocument.Parse(payload);
        return Guid.TryParseExact(document.RootElement.GetProperty("reference").GetString(), "D", out var reference)
            && Pending.TryGetValue(reference, out var turn) ? turn : null;
    }
}

internal sealed class TelegramPlanning(WorkQueue queue, TelegramPlanningTurns turns, IDomusMindDbContext db,
    TelegramShoppingAuthority authority, TimeProvider clock) : ITelegramFamilyActionPlanner
{
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
    };

    internal async Task<AgentDerivation> AuthorizeAsync(WorkItem item, int generation, CancellationToken ct)
    {
        if (item.DeadlineAt <= clock.GetUtcNow() || turns.Find(item.Payload) is not { } turn
            || item.Requester != turn.UserId
            || await CheckAsync(turn.Input, ct) != turn.UserId)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);

        IReadOnlySet<string> tools = new HashSet<string>(StringComparer.Ordinal);
        return AgentDerivation.Allowed(new AgentPrincipal(item.Id.Value, generation, item.RootId, item.Agent, turn.UserId,
            new RequestGrant(item.RootId, turn.UserId, tools), tools, item.Kind));
    }

    public async Task<TelegramFamilyIntent> PlanAsync(TelegramFamilyActionInput input, CancellationToken ct)
    {
        if (!TelegramFamilyIntentParser.BoundedText(input.Text, 2048) || input.Locale != "es"
            || input.AllowedIntents.Count is < 1 or > 4
            || input.AllowedIntents.Any(intent => intent is not ("agenda.create" or "shopping.create" or "shopping.add" or "shopping.purchase"))
            || await CheckAsync(input, ct) is not { } userId)
            return new TelegramFamilyIntent.Unavailable();

        var reference = Guid.NewGuid();
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var data = JsonSerializer.Serialize(new
        {
            text = input.Text,
            date = input.HouseholdDate,
            allowed = input.AllowedIntents,
            hasCurrentShoppingList = input.HasCurrentShoppingList,
        }, Wire);
        var turn = new TelegramPlanningTurns.Turn(input, userId, data, completion);
        if (!turns.Pending.TryAdd(reference, turn)) return new TelegramFamilyIntent.Unavailable();
        var timeout = TimeSpan.FromSeconds(25);
        try
        {
            await queue.EnqueueAsync(new EnqueueRequest(TelegramPlanningWork.Kind, "owl",
                JsonSerializer.Serialize(new { reference }), $"telegram-planning:{reference:N}", clock.GetUtcNow() + timeout, 1,
                Requester: userId, Routing: WorkRoutings.LocalOnly), ct);

            var reply = await completion.Task.WaitAsync(timeout, ct);
            if (await CheckAsync(input, ct) != userId) return new TelegramFamilyIntent.Unavailable();
            return ReadReply(input, reply);
        }
        catch (Exception error) when (error is JsonException or TimeoutException)
        {
            return new TelegramFamilyIntent.Unavailable();
        }
        finally
        {
            turns.Pending.TryRemove(reference, out _);
        }
    }

    internal async Task<string> InputForAsync(string payload, CancellationToken ct) =>
        turns.Find(payload) is { } turn && await CheckAsync(turn.Input, ct) == turn.UserId
            ? JsonSerializer.Serialize(new { text = turn.Data }) : """{"text":""}""";

    internal async Task CompleteAsync(WorkItemId id, int generation, string answer, CancellationToken ct)
    {
        if (await queue.GetAsync(id, ct) is not { Kind: TelegramPlanningWork.Kind } item
            || turns.Find(item.Payload) is not { } turn) return;
        if (await queue.CompleteAsync(id, generation, "{}", ct) == LeaseResult.Applied)
            turn.Completion.TrySetResult(answer);
    }

    private async Task<Guid?> CheckAsync(TelegramFamilyActionInput input, CancellationToken ct)
    {
        var execution = await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleOrDefaultAsync(row =>
            row.Id == input.TurnId && row.PairingId == input.PairingId && row.FamilyId == input.HouseholdId
            && row.IsFamilyAction && row.State == "Producing", ct);
        if (execution is null) return null;
        return (await authority.CurrentAsync(execution, false, ct))?.Binding.UserId;
    }

    private static TelegramFamilyIntent ReadReply(TelegramFamilyActionInput input, string text)
    {
        var reply = JsonSerializer.Deserialize<Reply>(text, Wire);
        if (reply is { Status: "proposed", Kind: { } kind, Reason: null }
            && input.AllowedIntents.Contains(kind, StringComparer.Ordinal))
            return TelegramFamilyIntentParser.ReadProposal(kind, reply.Arguments, input.HasCurrentShoppingList)
                ?? new TelegramFamilyIntent.Unavailable();
        if (reply is { Status: "clarify", Kind: null, Arguments.ValueKind: JsonValueKind.Undefined or JsonValueKind.Null }
            && reply.Reason is "ambiguous_time" or "missing_day" or "missing_subject" or "ambiguous_request" or "missing_list" or "missing_items")
            return new TelegramFamilyIntent.Clarify(reply.Reason);
        return reply is { Status: "unsupported", Kind: null, Reason: null, Arguments.ValueKind: JsonValueKind.Undefined or JsonValueKind.Null }
            ? new TelegramFamilyIntent.Unsupported() : new TelegramFamilyIntent.Unavailable();
    }

    private sealed record Reply(string Status, string? Kind, JsonElement Arguments, string? Reason);
}
