using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;

namespace DomusMind.Modules.Platform.Agents;

internal sealed class RememberedFactWork(WorkQueue queue, TimeProvider clock, TelegramPlanning? telegram = null) : IRememberedFactWork
{
    public async Task<RememberedFactAudience?> AudienceAsync(AgentPrincipal agent, CancellationToken ct)
    {
        if (await AgentAuthority.GetLiveClaimAsync(queue, clock, agent.ItemId, agent.Generation, ct) is not { } item
            || item.RootId != agent.RootId)
            return null;

        if (item.Kind == TelegramPlanningWork.Kind)
            return telegram is null ? null : await telegram.FactAudienceAsync(item.Payload, agent.MemberId, ct);
        if (item.Kind != AgentRequestPayload.Kind
            || await queue.GetAsync(new(agent.RootId), ct) is not { Kind: AgentRequestPayload.Kind } root
            || AgentRequestPayload.RequestedBy(root.Payload) != agent.MemberId
            || AgentRequestPayload.ConversationIdOf(root.Payload) is null
            || AgentRequestPayload.FamilyIdOf(root.Payload) is not { } family)
            return null;

        return new(family, agent.MemberId);
    }

    public async Task<bool> TrySpendAsync(AgentPrincipal agent, CancellationToken ct)
    {
        if (agent.Kind != TelegramPlanningWork.Kind) return true;
        return telegram is not null
            && await AgentAuthority.GetLiveClaimAsync(queue, clock, agent.ItemId, agent.Generation, ct) is { } item
            && telegram.TrySpend(item.Payload);
    }

    public async Task<bool> TrackAsync(AgentPrincipal agent, IReadOnlyList<RememberedFactVersion> evidence, CancellationToken ct)
    {
        if (await AgentAuthority.GetLiveClaimAsync(queue, clock, agent.ItemId, agent.Generation, ct) is not { } item)
            return false;
        return item.Kind != TelegramPlanningWork.Kind || telegram?.TrackFacts(item.Payload, evidence) == true;
    }
}
