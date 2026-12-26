using System.Collections.Concurrent;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

// Telegram already persists the original and the actor-bound clarification and confirmation.
// This bounded inference keeps only the lease and opaque turn reference in the work queue.
internal sealed class TelegramPlanningTurns
{
    internal sealed record Turn(TelegramPlanningScope Scope, Guid UserId, string Data,
        TaskCompletionSource<string> Completion);

    internal ConcurrentDictionary<Guid, Turn> Pending { get; } = new();
    internal Turn? Find(string payload)
    {
        using var document = JsonDocument.Parse(payload);
        return Guid.TryParseExact(document.RootElement.GetProperty("reference").GetString(), "D", out var reference)
            && Pending.TryGetValue(reference, out var turn) ? turn : null;
    }
}

internal sealed class TelegramPlanning(WorkQueue queue, TelegramPlanningTurns turns, ITelegramPlanningAuthority authority,
    TimeProvider clock) : ITelegramPlanningWork
{
    internal async Task<AgentDerivation> AuthorizeAsync(WorkItem item, int generation, CancellationToken ct)
    {
        if (item.DeadlineAt <= clock.GetUtcNow() || turns.Find(item.Payload) is not { } turn
            || item.Requester != turn.UserId
            || await authority.ResolveAsync(turn.Scope, ct) != turn.UserId)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);

        IReadOnlySet<string> tools = new HashSet<string>(StringComparer.Ordinal);
        return AgentDerivation.Allowed(new AgentPrincipal(item.Id.Value, generation, item.RootId, item.Agent, turn.UserId,
            new RequestGrant(item.RootId, turn.UserId, tools), tools, item.Kind));
    }

    public async Task<string?> InterpretAsync(TelegramPlanningInput input, CancellationToken ct)
    {
        if (await authority.ResolveAsync(input.Scope, ct) is not { } userId) return null;

        var reference = Guid.NewGuid();
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var data = JsonSerializer.Serialize(new
        {
            text = input.Text,
            date = input.HouseholdDate,
            allowed = input.AllowedIntents,
            hasCurrentShoppingList = input.HasCurrentShoppingList,
        });
        var turn = new TelegramPlanningTurns.Turn(input.Scope, userId, data, completion);
        if (!turns.Pending.TryAdd(reference, turn)) return null;
        var timeout = TimeSpan.FromSeconds(25);
        try
        {
            await queue.EnqueueAsync(new EnqueueRequest(TelegramPlanningWork.Kind, "owl",
                JsonSerializer.Serialize(new { reference }), $"telegram-planning:{reference:N}", clock.GetUtcNow() + timeout, 1,
                Requester: userId, Routing: WorkRoutings.LocalOnly), ct);

            var reply = await completion.Task.WaitAsync(timeout, ct);
            return await authority.ResolveAsync(input.Scope, ct) == userId ? reply : null;
        }
        catch (TimeoutException)
        {
            return null;
        }
        finally
        {
            turns.Pending.TryRemove(reference, out _);
        }
    }

    internal async Task<string> InputForAsync(string payload, CancellationToken ct) =>
        turns.Find(payload) is { } turn && await authority.ResolveAsync(turn.Scope, ct) == turn.UserId
            ? JsonSerializer.Serialize(new { text = turn.Data }) : """{"text":""}""";

    internal async Task CompleteAsync(WorkItemId id, int generation, string answer, CancellationToken ct)
    {
        if (await queue.GetAsync(id, ct) is not { Kind: TelegramPlanningWork.Kind } item
            || turns.Find(item.Payload) is not { } turn) return;
        if (await queue.CompleteAsync(id, generation, "{}", ct) == LeaseResult.Applied)
            turn.Completion.TrySetResult(answer);
    }

}
