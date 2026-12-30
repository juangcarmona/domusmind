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
        TaskCompletionSource<string> Completion, bool CanRecall, TurnBudget Budget,
        Guid? ParentId = null, int ParentGeneration = 0);
    internal sealed class TurnBudget
    {
        internal ConcurrentDictionary<RememberedFactVersion, byte> Facts { get; } = new();
        internal ConcurrentQueue<TelegramToolEvidence> Evidence { get; } = new();
        internal ConcurrentDictionary<Guid, byte> Children { get; } = new();
        internal int Calls;
        internal int Offer;
        internal int LookBack;
    }

    internal ConcurrentDictionary<Guid, Turn> Pending { get; } = new();
    internal Turn? Find(string payload)
    {
        using var document = JsonDocument.Parse(payload);
        return Guid.TryParseExact(document.RootElement.GetProperty("reference").GetString(), "D", out var reference)
            && Pending.TryGetValue(reference, out var turn) ? turn : null;
    }
}

internal sealed class TelegramPlanning(WorkQueue queue, TelegramPlanningTurns turns, TimeProvider clock, ITelegramPlanningAuthority? authority = null,
    IRememberedFactEvidence? facts = null, ITelegramConversationTools? conversationTools = null) : ITelegramPlanningWork
{
    internal async Task<AgentDerivation> AuthorizeAsync(WorkItem item, int generation, CancellationToken ct)
    {
        if (authority is null || item.DeadlineAt <= clock.GetUtcNow() || turns.Find(item.Payload) is not { } turn
            || turn.ParentId is { } parent && !await AgentAuthority.IsLiveClaimAsync(queue, clock, parent, turn.ParentGeneration, ct)
            || item.Requester != turn.UserId
            || AgentRequestPayload.FamilyIdOf(item.Payload) != turn.Scope.HouseholdId
            || await authority.ResolveAsync(turn.Scope, ct) != turn.UserId)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);

        var tools = new HashSet<string>(StringComparer.Ordinal);
        if (turn.CanRecall) tools.Add(ToolNames.RecallRememberedFacts);
        tools.Add(TelegramToolNames.Invoke);
        if (item.Depth == 0 && (await DelegatesAsync(item.Payload, ct)).Length != 0)
            tools.UnionWith([ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult]);
        return AgentDerivation.Allowed(new AgentPrincipal(item.Id.Value, generation, item.RootId, item.Agent, turn.UserId,
            new RequestGrant(item.RootId, turn.UserId, tools), tools, item.Kind));
    }

    public async Task<string?> InterpretAsync(TelegramPlanningInput input, CancellationToken ct) =>
        (await InterpretWithFactsAsync(input, ct))?.Plan;

    public async Task<TelegramPlanningReply?> InterpretWithFactsAsync(TelegramPlanningInput input, CancellationToken ct)
    {
        if (authority is null || await authority.ResolveAsync(input.Scope, ct) is not { } userId) return null;

        var reference = Guid.NewGuid();
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var data = JsonSerializer.Serialize(new
        {
            text = input.Text, localTime = input.LocalTime, localDayOfWeek = input.LocalTime.DayOfWeek.ToString(), timeZone = input.TimeZone,
            language = input.LanguageCode, requester = input.Requester, recentExchange = input.RecentExchange,
            groupMessagesSinceExchange = input.GroupMessagesSinceExchange,
        });
        var canRecall = facts is not null && await authority.ResolveFactAudienceAsync(input.Scope, ct) == userId
            && await facts.HasFamilyFactsAsync(input.Scope.HouseholdId, ct);
        var turn = new TelegramPlanningTurns.Turn(input.Scope, userId, data, completion, canRecall, new());
        if (!turns.Pending.TryAdd(reference, turn)) return null;
        var timeout = TimeSpan.FromSeconds(45);
        try
        {
            var familyId = input.Scope.HouseholdId;
            var agent = AgentRequestPayload.DefaultAgent;
            if (await queue.EnqueueFamilyRequestAsync(familyId, new EnqueueRequest(TelegramPlanningWork.Kind, agent,
                    JsonSerializer.Serialize(new { reference, familyId }), $"telegram-planning:{reference:N}", clock.GetUtcNow() + timeout, 1,
                    Requester: userId, Routing: WorkRoutings.LocalOnly), ct) is null)
                return null;

            var reply = await completion.Task.WaitAsync(timeout, ct);
            var recalled = turn.Budget.Facts.Keys.ToArray();
            return await authority.ResolveAsync(input.Scope, ct) == userId
                   && await queue.IsFamilyAgentAdmittedAsync(familyId, agent, ct)
                   && (recalled.Length == 0 || await FactAudienceAsync(turn, userId, ct) is { } audience
                       && await facts!.IsCurrentAsync(audience, recalled, ct))
                ? new(reply, recalled, turn.Budget.Evidence.ToArray())
                : null;
        }
        catch (TimeoutException)
        {
            return null;
        }
        finally
        {
            turns.Pending.TryRemove(reference, out _);
            foreach (var child in turn.Budget.Children.Keys) turns.Pending.TryRemove(child, out _);
        }
    }

    internal async Task<string[]> FactToolsAsync(string payload, string agent, CancellationToken ct)
    {
        if (authority is null || turns.Find(payload) is not { } turn || await authority.ResolveAsync(turn.Scope, ct) != turn.UserId) return [];
        var available = conversationTools is not null
            ? await conversationTools.AllowedAsync(turn.Scope, ct) : [];
        var allowed = turn.ParentId is null ? available : available.Where(ToolsFor(agent).Contains).ToArray();
        var result = allowed.ToList();
        if (turn.CanRecall && await FactAudienceAsync(turn, turn.UserId, ct) is not null)
            result.Add(ToolNames.RecallRememberedFacts);
        if (turn.ParentId is null && (await DelegatesAsync(payload, ct)).Length != 0)
            result.AddRange([ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult]);
        return [.. result];
    }

    internal async Task<CallResult<TelegramToolResponse>> InvokeAsync(AgentPrincipal agent, TelegramToolCall call, CancellationToken ct)
    {
        if (authority is null || conversationTools is null || await AgentAuthority.GetLiveClaimAsync(queue, clock, agent.ItemId, agent.Generation, ct) is not { } item
            || turns.Find(item.Payload) is not { } turn)
            return CallResult<TelegramToolResponse>.Failed(CallStatus.Conflict);
        if (Interlocked.Increment(ref turn.Budget.Calls) > 16)
            return CallResult<TelegramToolResponse>.Failed(CallStatus.Exhausted);
        if (!(await conversationTools.AllowedAsync(turn.Scope, ct)).Contains(call.Name, StringComparer.Ordinal)
            || turn.ParentId is not null && !ToolsFor(agent.Agent).Contains(call.Name))
            return CallResult<TelegramToolResponse>.Failed(CallStatus.Forbidden);
        if (call.Name == TelegramToolNames.ReadRecentMessages && Interlocked.Exchange(ref turn.Budget.LookBack, 1) != 0)
            return CallResult<TelegramToolResponse>.Failed(CallStatus.Exhausted);
        var isOffer = call.Name is TelegramToolNames.AskClarification or TelegramToolNames.OfferPlan or TelegramToolNames.OfferShopping or ToolNames.OfferHomeAction or TelegramToolNames.OfferAgendaAssignment;
        if (isOffer && Interlocked.Exchange(ref turn.Budget.Offer, 1) != 0)
            return CallResult<TelegramToolResponse>.Failed(CallStatus.Forbidden);
        var result = await conversationTools.InvokeAsync(turn.Scope, call.Name, call.Arguments, ct);
        if (result is null)
        {
            if (isOffer) Interlocked.Exchange(ref turn.Budget.Offer, 0);
            return CallResult<TelegramToolResponse>.Failed(CallStatus.Invalid);
        }
        if (await authority.ResolveAsync(turn.Scope, ct) != turn.UserId
            || await AgentAuthority.GetLiveClaimAsync(queue, clock, agent.ItemId, agent.Generation, ct) is null)
            return CallResult<TelegramToolResponse>.Failed(CallStatus.Conflict);
        if (result.Output.Length > 24000) return CallResult<TelegramToolResponse>.Failed(CallStatus.Invalid);
        if (result.Evidence is { } evidence) turn.Budget.Evidence.Enqueue(evidence);
        return CallResult<TelegramToolResponse>.Ok(new(result.Output));
    }

    internal async Task<RememberedFactAudience?> FactAudienceAsync(string payload, Guid account, CancellationToken ct) =>
        turns.Find(payload) is { } turn ? await FactAudienceAsync(turn, account, ct) : null;

    private async Task<RememberedFactAudience?> FactAudienceAsync(TelegramPlanningTurns.Turn turn, Guid account, CancellationToken ct) =>
        authority is not null && turn.CanRecall && account == turn.UserId && await authority.ResolveFactAudienceAsync(turn.Scope, ct) == account
            ? new(turn.Scope.HouseholdId, null) : null;

    internal bool TrySpend(string payload) => turns.Find(payload) is { } turn && Interlocked.Increment(ref turn.Budget.Calls) <= 16;

    internal bool TrackFacts(string payload, IReadOnlyList<RememberedFactVersion> evidence)
    {
        if (turns.Find(payload) is not { CanRecall: true } turn) return false;
        foreach (var fact in evidence) turn.Budget.Facts.TryAdd(fact, 0);
        return true;
    }

    internal async Task<string> InputForAsync(string payload, CancellationToken ct) =>
        authority is not null && turns.Find(payload) is { } turn && AgentRequestPayload.FamilyIdOf(payload) == turn.Scope.HouseholdId
        && await authority.ResolveAsync(turn.Scope, ct) == turn.UserId
            ? turn.Data : """{"text":""}""";

    internal async Task<string[]> DelegatesAsync(string payload, CancellationToken ct)
    {
        if (conversationTools is null || turns.Find(payload) is not { ParentId: null } turn) return [];
        var available = await conversationTools.AllowedAsync(turn.Scope, ct);
        return (AgentCatalogue.Find(AgentCatalogue.Owl)?.Delegates ?? [])
            .Where(name => ToolsFor(name).Any(available.Contains)).ToArray();
    }

    private static IReadOnlySet<string> ToolsFor(string agent) => agent switch
    {
        "beaver" => new HashSet<string>([ToolNames.SearchKnowledge]),
        AgentCatalogue.Elephant => new HashSet<string>([ToolNames.ReadAgenda, TelegramToolNames.ReadTasks]),
        AgentCatalogue.Squirrel => new HashSet<string>([ToolNames.ReadShopping, TelegramToolNames.ReadSharedLists]),
        AgentCatalogue.Gecko => new HashSet<string>([ToolNames.ListHomeEntities, ToolNames.ReadHome]),
        _ => new HashSet<string>(),
    };

    internal async Task<CallResult<DelegatedWorkResponse>> DelegateAsync(AgentPrincipal agent, string payload,
        string specialist, string question, string key, string? part, CancellationToken ct)
    {
        if (turns.Find(payload) is not { ParentId: null } turn ||
            !(await DelegatesAsync(payload, ct)).Contains(specialist, StringComparer.Ordinal))
            return CallResult<DelegatedWorkResponse>.Failed(CallStatus.Forbidden);
        if (!TrySpend(payload)) return CallResult<DelegatedWorkResponse>.Failed(CallStatus.Exhausted);
        var reference = Guid.NewGuid();
        var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(turn.Data)!;
        data.Remove("recentExchange");
        data.Remove("groupMessagesSinceExchange");
        data["text"] = JsonSerializer.SerializeToElement(question);
        var child = turn with { Data = JsonSerializer.Serialize(data), ParentId = agent.ItemId,
            ParentGeneration = agent.Generation, Completion = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        turn.Budget.Children[reference] = 0;
        turns.Pending[reference] = child;
        var familyId = turn.Scope.HouseholdId;
        var queued = await queue.DelegateAsync(new(agent.RootId, agent.ItemId, specialist,
            JsonSerializer.Serialize(new { reference, familyId }), key, part, TelegramPlanningWork.Kind), ct);
        if (queued.Outcome != DelegationOutcome.Created)
        {
            turns.Pending.TryRemove(reference, out _);
            turn.Budget.Children.TryRemove(reference, out _);
        }
        if (queued.Outcome == DelegationOutcome.BudgetExhausted)
            return CallResult<DelegatedWorkResponse>.Failed(CallStatus.Exhausted);
        if (queued.Outcome == DelegationOutcome.AgentUnavailable)
            return CallResult<DelegatedWorkResponse>.Failed(CallStatus.Forbidden);
        var contributions = await queue.ContributionsAsync(agent.RootId, ct);
        return contributions.FirstOrDefault(x => x.ChildId == queued.ChildId) is { } entry
            ? CallResult<DelegatedWorkResponse>.Ok(new(key, entry.Agent, entry.Part, entry.Status))
            : CallResult<DelegatedWorkResponse>.Failed(CallStatus.Conflict);
    }

    internal async Task<string?> ChildAnswerAsync(Guid child, CancellationToken ct) =>
        await queue.GetAsync(new WorkItemId(child), ct) is { Kind: TelegramPlanningWork.Kind } item
            && turns.Find(item.Payload) is { ParentId: not null } turn && turn.Completion.Task.IsCompletedSuccessfully
            ? turn.Completion.Task.Result : null;

    internal async Task NotifyFailedAsync(Guid item, CancellationToken ct)
    {
        if (await queue.GetAsync(new WorkItemId(item), ct) is { } failed && turns.Find(failed.Payload) is { } turn)
            turn.Completion.TrySetResult("");
    }

    internal async Task<LeaseResult> CompleteAsync(WorkItemId id, int generation, string answer, CancellationToken ct)
    {
        if (await queue.GetAsync(id, ct) is not { Kind: TelegramPlanningWork.Kind } item
            || turns.Find(item.Payload) is not { } turn) return LeaseResult.Stale;

        var result = await queue.CompleteAsync(id, generation, "{}", ct);
        if (result == LeaseResult.Applied) turn.Completion.TrySetResult(answer);
        return result;
    }

}
