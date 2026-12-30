using System.Collections.Concurrent;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;

namespace DomusMind.Modules.Platform.Agents;

// Telegram already persists the original and the actor-bound clarification and confirmation.
// The queue keeps the lease, verified household ID and opaque turn reference, never the message.
internal sealed class TelegramPlanningTurns
{
    internal sealed record Turn(TelegramPlanningScope Scope, Guid UserId, string Data,
        TaskCompletionSource<string> Completion, bool CanRecall)
    {
        internal ConcurrentDictionary<RememberedFactVersion, byte> Facts { get; } = new();
    }

    internal ConcurrentDictionary<Guid, Turn> Pending { get; } = new();
    internal Turn? Find(string payload)
    {
        using var document = JsonDocument.Parse(payload);
        return Guid.TryParseExact(document.RootElement.GetProperty("reference").GetString(), "D", out var reference)
            && Pending.TryGetValue(reference, out var turn) ? turn : null;
    }
}

internal sealed class TelegramPlanning(WorkQueue queue, TelegramPlanningTurns turns, ITelegramPlanningAuthority authority,
    TimeProvider clock, IRememberedFactEvidence? facts = null) : ITelegramPlanningWork
{
    internal async Task<AgentDerivation> AuthorizeAsync(WorkItem item, int generation, CancellationToken ct)
    {
        if (item.DeadlineAt <= clock.GetUtcNow() || turns.Find(item.Payload) is not { } turn
            || item.Requester != turn.UserId
            || AgentRequestPayload.FamilyIdOf(item.Payload) != turn.Scope.HouseholdId
            || await authority.ResolveAsync(turn.Scope, ct) != turn.UserId)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);

        IReadOnlySet<string> tools = turn.CanRecall
            ? new HashSet<string>([ToolNames.RecallRememberedFacts], StringComparer.Ordinal)
            : new HashSet<string>(StringComparer.Ordinal);
        return AgentDerivation.Allowed(new AgentPrincipal(item.Id.Value, generation, item.RootId, item.Agent, turn.UserId,
            new RequestGrant(item.RootId, turn.UserId, tools), tools, item.Kind));
    }

    public async Task<string?> InterpretAsync(TelegramPlanningInput input, CancellationToken ct) =>
        (await InterpretWithFactsAsync(input, ct))?.Plan;

    public async Task<TelegramPlanningReply?> InterpretWithFactsAsync(TelegramPlanningInput input, CancellationToken ct)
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
            purpose = input.Scope.Purpose == TelegramPlanningPurpose.HomeRead ? "home_read" : "family_action",
            language = input.LanguageCode,
        });
        var canRecall = facts is not null && await authority.ResolveFactAudienceAsync(input.Scope, ct) == userId
            && await facts.HasFamilyFactsAsync(input.Scope.HouseholdId, ct);
        var turn = new TelegramPlanningTurns.Turn(input.Scope, userId, data, completion, canRecall);
        if (!turns.Pending.TryAdd(reference, turn)) return null;
        var timeout = TimeSpan.FromSeconds(25);
        try
        {
            var familyId = input.Scope.HouseholdId;
            var agent = AgentRequestPayload.DefaultAgent;
            if (await queue.EnqueueFamilyRequestAsync(familyId, new EnqueueRequest(TelegramPlanningWork.Kind, agent,
                    JsonSerializer.Serialize(new { reference, familyId }), $"telegram-planning:{reference:N}", clock.GetUtcNow() + timeout, 1,
                    Requester: userId, Routing: WorkRoutings.LocalOnly), ct) is null)
                return null;

            var reply = await completion.Task.WaitAsync(timeout, ct);
            var recalled = turn.Facts.Keys.ToArray();
            return await authority.ResolveAsync(input.Scope, ct) == userId
                   && await queue.IsFamilyAgentAdmittedAsync(familyId, agent, ct)
                   && (recalled.Length == 0 || await FactAudienceAsync(turn, userId, ct) is { } audience
                       && await facts!.IsCurrentAsync(audience, recalled, ct))
                ? new(reply, recalled)
                : null;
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

    internal async Task<string[]> FactToolsAsync(string payload, CancellationToken ct) =>
        turns.Find(payload) is { CanRecall: true } turn && await FactAudienceAsync(turn, turn.UserId, ct) is not null
            ? [ToolNames.RecallRememberedFacts] : [];

    internal async Task<RememberedFactAudience?> FactAudienceAsync(string payload, Guid account, CancellationToken ct) =>
        turns.Find(payload) is { } turn ? await FactAudienceAsync(turn, account, ct) : null;

    private async Task<RememberedFactAudience?> FactAudienceAsync(TelegramPlanningTurns.Turn turn, Guid account, CancellationToken ct) =>
        turn.CanRecall && account == turn.UserId && await authority.ResolveFactAudienceAsync(turn.Scope, ct) == account
            ? new(turn.Scope.HouseholdId, null) : null;

    internal bool TrackFacts(string payload, IReadOnlyList<RememberedFactVersion> evidence)
    {
        if (turns.Find(payload) is not { CanRecall: true } turn) return false;
        foreach (var fact in evidence) turn.Facts.TryAdd(fact, 0);
        return true;
    }

    internal async Task<string> InputForAsync(string payload, CancellationToken ct) =>
        turns.Find(payload) is { } turn && AgentRequestPayload.FamilyIdOf(payload) == turn.Scope.HouseholdId
        && await authority.ResolveAsync(turn.Scope, ct) == turn.UserId
            ? JsonSerializer.Serialize(new { text = turn.Data }) : """{"text":""}""";

    internal async Task<LeaseResult> CompleteAsync(WorkItemId id, int generation, string answer, CancellationToken ct)
    {
        if (await queue.GetAsync(id, ct) is not { Kind: TelegramPlanningWork.Kind } item
            || turns.Find(item.Payload) is not { } turn) return LeaseResult.Stale;

        var result = await queue.CompleteAsync(id, generation, "{}", ct);
        if (result == LeaseResult.Applied) turn.Completion.TrySetResult(answer);
        return result;
    }

}
