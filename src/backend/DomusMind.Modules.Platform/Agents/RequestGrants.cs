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
        improvement ? ProposalTools : AgentCatalogue.Capabilities(agent);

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

        var admittedAsAdult = AgentRequestPayload.IsAdultConversation(item.Payload);
        var admittedAsChild = AgentRequestPayload.IsChildConversation(item.Payload);
        var linked = (admittedAsAdult || admittedAsChild) && AgentRequestPayload.FamilyIdOf(item.Payload) is { } chatFamily && members is not null
            ? await members.FindMemberByAccountAsync(chatFamily, member, cancellationToken)
            : null;
        var adultChat = admittedAsAdult && linked is { Role: "Adult" };
        var childChat = admittedAsChild && linked is { Role: "Child" };
        var setupManager = AgentRequestPayload.IsHomeSetupManager(item.Payload);
        if (setupManager && linked is not { Role: "Adult", IsManager: true }) return null;
        // An admitted adult chat may have already read adult-only data directly through Owl.
        if ((admittedAsAdult || AgentCatalogue.RequiresAdultChat(item.Agent)) && !adultChat)
            return null;

        // Once an adult-only part is admitted, the root cannot relay its answer after that authorization is lost.
        if (item.Agent == AgentCatalogue.Owl)
        {
            var specialists = await queue.SpecialistContributionsAsync(item.Id, cancellationToken);
            if (!adultChat && specialists.Any(part => AgentCatalogue.RequiresAdultChat(part.Agent)))
                return null;
            foreach (var specialist in specialists.Where(part => part.Completed))
                if (AgentRequestPayload.FamilyIdOf(item.Payload) is not { } family ||
                    !await queue.IsFamilyAgentAdmittedAsync(family, specialist.Agent, cancellationToken))
                    return null;
        }

        var tools = AgentCatalogue.ToolsForRequest(adultChat, childChat);
        if (AgentRequestPayload.ConversationIdOf(item.Payload) is not null)
            tools = tools.Concat(AgentCatalogue.PrivateHomeReferenceTools).Append(ToolNames.RecallRememberedFacts).ToHashSet(StringComparer.Ordinal);
        if (setupManager)
            tools = tools.Concat([ToolNames.InspectHomeSetup, ToolNames.ProposeHomeClassification]).ToHashSet(StringComparer.Ordinal);

        // The existing memory routes are available only on ordinary work admitted for an adult household conversation.
        var memory = adultChat && AgentRequestPayload.FamilyIdOf(item.Payload) is { } familyId
            ? new HouseholdMemoryGrant(familyId,
                AgentMemoryAccess.Read | AgentMemoryAccess.Write | AgentMemoryAccess.ReadHandoff | AgentMemoryAccess.WriteHandoff)
            : null;
        return new RequestGrant(rootId, member, tools, memory);
    }
}
