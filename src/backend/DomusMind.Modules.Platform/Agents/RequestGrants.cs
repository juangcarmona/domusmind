using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;
using DomusMind.Modules.Platform.Skills;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// The grant is the requester's admitted request (BR-AGENT-WORK-IS-GRANTED): the member who made it, and the tools of the
/// family agents. Named grants, when they exist, change this one class.
/// </summary>
internal sealed class RequestGrants(WorkQueue queue, IPlatformOperators operators, IUserFamilyAccessReader households, IHouseholdReader? members = null) : IAgentGrants
{
    private static readonly string[] ProposalTools = [ToolNames.ProposeSkillVersion];

    internal static IReadOnlyList<string> ToolsFor(AgentCatalogue.Entry agent, bool improvement) =>
        improvement ? ProposalTools : agent.Tools;

    public async Task<RequestGrant?> GrantForAsync(Guid rootId, Guid member, CancellationToken cancellationToken)
    {
        var item = await queue.GetAsync(new WorkItemId(rootId), cancellationToken);
        if (item is not { Kind: AgentRequestPayload.Kind } || AgentRequestPayload.RequestedBy(item.Payload) != member)
            return null;

        if (AgentRequestPayload.ConversationIdOf(item.Payload) is not null
            && (AgentRequestPayload.FamilyIdOf(item.Payload) is not { } household ||
                await households.GetFamilyIdForUserAsync(member, cancellationToken) != household))
            return null;

        if (AgentRequestPayload.IsSkillImprovement(item.Payload))
            return operators.IsOperator(member)
                ? new RequestGrant(rootId, member, new HashSet<string>(ProposalTools, StringComparer.Ordinal))
                : null;

        // This first Elephant slice requires an adult's native private chat; child Agenda grants are a separate policy.
        if (item.Agent == AgentCatalogue.Elephant &&
            (members is null || AgentRequestPayload.ConversationIdOf(item.Payload) is null ||
             AgentRequestPayload.FamilyIdOf(item.Payload) is not { } family ||
             await members.FindMemberByAccountAsync(family, member, cancellationToken) is not { Role: "Adult" }))
            return null;

        return new RequestGrant(rootId, member, AgentCatalogue.AllTools());
    }
}
