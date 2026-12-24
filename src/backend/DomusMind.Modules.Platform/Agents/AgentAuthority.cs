using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// Derives the principal of a work token from the stored item on every call (ADR-0022 decision 3): the agent is the stored
/// agent, the member is the requester recorded on the request, the grant is the requester's admitted request and the tools
/// are the catalogue tools of the agent that the grant allows. Nothing comes from what the agents host sends.
/// </summary>
internal sealed class AgentAuthority(WorkQueue queue, TimeProvider clock, IAgentGrants grants) : IAgentAuthority
{
    public async Task<AgentDerivation> DeriveAsync(WorkTokenSubject? subject, CancellationToken cancellationToken)
    {
        if (subject is null) return AgentDerivation.Refused(AgentRefusal.Unauthorized);

        var check = await WorkCall.CheckAsync(queue, clock, subject.ItemId, subject.Generation, cancellationToken);
        if (check.Refusal is { } refusal) return AgentDerivation.Refused(refusal);

        var item = check.Item!;
        if (item.Kind != AgentRequestPayload.Kind || AgentCatalogue.Find(item.Agent) is not { } agent)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);
        if (AgentRequestPayload.RequestedBy(item.Payload) is not { } member)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);

        // Budget, grant and cancellation live on the root; a delegated part resolves to the request it belongs to.
        var rootId = item.RootId;
        if (await grants.GrantForAsync(rootId, member, cancellationToken) is not { } grant)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);

        var tools = agent.Tools.Where(grant.Tools.Contains).ToHashSet(StringComparer.Ordinal);
        return AgentDerivation.Allowed(new AgentPrincipal(item.Id.Value, subject.Generation, rootId, agent.Name, member, grant, tools));
    }
}
