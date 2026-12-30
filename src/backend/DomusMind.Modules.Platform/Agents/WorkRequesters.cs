using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Answers which member a live claim works for. A stale claim or a work item of another kind has no requester.</summary>
internal sealed class WorkRequesters(WorkQueue queue, TimeProvider clock) : IWorkRequesters, IPrivateAgentRequests
{
    public async Task<Guid?> RequesterOfAsync(Guid itemId, int generation, CancellationToken cancellationToken)
    {
        var item = await AgentAuthority.GetLiveClaimAsync(queue, clock, itemId, generation, cancellationToken);
        return item is { Kind: AgentRequestPayload.Kind }
            ? AgentRequestPayload.RequestedBy(item.Payload)
            : null;
    }

    public async Task<PrivateAgentRequest?> ReadAsync(AgentPrincipal agent, CancellationToken cancellationToken)
    {
        if (await AgentAuthority.GetLiveClaimAsync(queue, clock, agent.ItemId, agent.Generation, cancellationToken)
                is not { Kind: AgentRequestPayload.Kind } item || item.RootId != agent.RootId)
            return null;

        var root = await queue.GetAsync(new(agent.RootId), cancellationToken);
        if (root is not { Kind: AgentRequestPayload.Kind }
            || AgentRequestPayload.IsSkillImprovement(root.Payload)
            || AgentRequestPayload.ConversationIdOf(root.Payload) is null
            || AgentRequestPayload.RequestedBy(root.Payload) != agent.MemberId
            || AgentRequestPayload.FamilyIdOf(root.Payload) is not { } family)
            return null;

        return new(family, agent.MemberId, agent.RootId, AgentRequestPayload.TextOf(root.Payload));
    }
}
