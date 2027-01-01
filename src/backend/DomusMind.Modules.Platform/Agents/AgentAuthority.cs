using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Triggers;
using DomusMind.Modules.Platform.Requests;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// Derives the principal of a work token from the stored item on every call (ADR-0022 decision 3): the agent is the stored
/// agent, the member is the requester recorded on the request, the grant is the requester's admitted request and the tools
/// are the catalogue tools of the agent that the grant allows. Nothing comes from what the agents host sends.
/// </summary>
internal sealed class AgentAuthority(WorkQueue queue, TimeProvider clock, IAgentGrants grants, TelegramPlanning? telegram = null, PersonalAgentWorkAdmission? personalAgents = null, OperatorNodeAdmission? operatorNodes = null, AgendaAssignmentRuns? assignments = null) : IAgentAuthority
{
    internal static async Task<bool> IsLiveClaimAsync(
        WorkQueue queue, TimeProvider clock, Guid itemId, int generation, CancellationToken cancellationToken) =>
        await GetLiveClaimAsync(queue, clock, itemId, generation, cancellationToken) is not null;

    internal static async Task<WorkItem?> GetLiveClaimAsync(
        WorkQueue queue, TimeProvider clock, Guid itemId, int generation, CancellationToken cancellationToken)
    {
        var check = await WorkCall.CheckAsync(queue, clock, itemId, generation, cancellationToken);
        return check is { Refusal: null, Item: { Status: WorkStatus.Claimed } item } ? item : null;
    }

    public async Task<AgentDerivation> DeriveAsync(WorkTokenSubject? subject, CancellationToken cancellationToken)
    {
        if (subject is null) return AgentDerivation.Refused(AgentRefusal.Unauthorized);

        var check = await WorkCall.CheckAsync(queue, clock, subject.ItemId, subject.Generation, cancellationToken);
        if (check.Refusal is { } refusal) return AgentDerivation.Refused(refusal);

        var item = check.Item!;
        if (item.Kind is OperatorNodeWork.Kind or IsolatedNodeWork.Kind or RepositoryPreparationWork.Kind or RepositoryApplicationWork.Kind)
            return operatorNodes is null ? AgentDerivation.Refused(AgentRefusal.Forbidden)
                : await operatorNodes.AuthorizeAsync(item, subject.Generation, cancellationToken);
        if (item.Kind == PersonalAgentWork.Kind)
            return personalAgents is null ? AgentDerivation.Refused(AgentRefusal.Forbidden)
                : await personalAgents.AuthorizeAsync(item, subject.Generation, cancellationToken);
        if (item.Kind == TelegramPlanningWork.Kind)
            return telegram is null ? AgentDerivation.Refused(AgentRefusal.Forbidden)
                : await telegram.AuthorizeAsync(item, subject.Generation, cancellationToken);
        if (item.Kind == TriggerRunPayload.Kind)
            return assignments is null || await assignments.PermitsModelAsync(item, cancellationToken)
                ? TriggerRun(item, subject)
                : AgentDerivation.Refused(AgentRefusal.Forbidden);
        if (SkillWorkKinds.Is(item.Kind)) return SkillWorkPrincipal(item, subject.Generation);
        if (item.Kind != AgentRequestPayload.Kind || AgentCatalogue.Find(item.Agent) is not { } agent)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);
        if (AgentRequestPayload.RequestedBy(item.Payload) is not { } member)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);

        // Budget, grant and cancellation live on the root; a delegated part resolves to the request it belongs to.
        var rootId = item.RootId;
        if (await grants.GrantForAsync(rootId, member, cancellationToken) is not { } grant)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);

        var improvement = AgentRequestPayload.IsSkillImprovement(item.Payload);
        var tools = RequestGrants.ToolsFor(agent, improvement).Where(grant.Tools.Contains).ToHashSet(StringComparer.Ordinal);
        if (!improvement && AgentCatalogue.RequiresAdultChat(agent.Name) && !agent.Tools.All(tools.Contains))
            return AgentDerivation.Refused(AgentRefusal.Forbidden);
        if (item.Depth != 0)
        {
            tools.Remove(ToolNames.AddShopping);
            tools.Remove(TelegramToolNames.OfferPlan);
        }
        return AgentDerivation.Allowed(new AgentPrincipal(item.Id.Value, subject.Generation, rootId, agent.Name, member, grant, tools));
    }

    /// <summary>
    /// A scheduled run acts for no member and holds no tool: it summarises the text the core put in its input and reaches the
    /// model only through the core. Every typed tool route refuses it (BR-AGENT-WORK-IS-GRANTED: an enabled trigger covers
    /// nothing beyond that input).
    /// </summary>
    private static AgentDerivation TriggerRun(WorkItem item, WorkTokenSubject subject) =>
        AgentCatalogue.Find(item.Agent) is not { } agent
            ? AgentDerivation.Refused(AgentRefusal.Forbidden)
            : AgentDerivation.Allowed(new AgentPrincipal(
                item.Id.Value, subject.Generation, item.RootId, agent.Name, Guid.Empty,
                new RequestGrant(item.RootId, Guid.Empty, new HashSet<string>(StringComparer.Ordinal)), new HashSet<string>(StringComparer.Ordinal)));

    /// <summary>
    /// Skill work belongs to a skill of a catalogue agent and to no member: it has no requester, no grant and no tools, so the agent
    /// routes that need a member or a tool refuse it, and only the routes that report on the item itself accept it.
    /// </summary>
    private static AgentDerivation SkillWorkPrincipal(WorkItem item, int generation)
    {
        if (AgentCatalogue.Find(item.Agent) is null) return AgentDerivation.Refused(AgentRefusal.Forbidden);
        IReadOnlySet<string> none = new HashSet<string>(StringComparer.Ordinal);
        return AgentDerivation.Allowed(new AgentPrincipal(
            item.Id.Value, generation, item.RootId, item.Agent, Guid.Empty, new RequestGrant(item.RootId, Guid.Empty, none), none, item.Kind));
    }
}
