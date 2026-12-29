using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

internal sealed record GetFamilyAgentsQuery : IQuery<IReadOnlyList<FamilyAgentModel>?>;

internal sealed class GetFamilyAgents(ICurrentUser user, IUserFamilyAccessReader households, WorkQueue queue, IHouseholdReader members)
    : IQueryHandler<GetFamilyAgentsQuery, IReadOnlyList<FamilyAgentModel>?>
{
    public async Task<IReadOnlyList<FamilyAgentModel>?> Handle(GetFamilyAgentsQuery query, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } userId || await households.GetFamilyIdForUserAsync(userId, cancellationToken) is not { } family)
            return null;

        var agents = await queue.ReadFamilyAgentAvailabilityAsync(family, cancellationToken);
        var linked = await members.FindMemberByAccountAsync(family, userId, cancellationToken);
        if (linked is { Role: "Adult", IsManager: true }) return agents;

        var adult = linked is { Role: "Adult" };
        return agents.Where(agent => adult || !AgentCatalogue.RequiresAdultChat(agent.Id))
            .Select(agent => agent with
            {
                Tools = agent.Tools.Where(tool => tool is not (ToolNames.InspectHomeSetup or ToolNames.ProposeHomeClassification)).ToArray(),
                Delegates = adult ? agent.Delegates : agent.Delegates.Where(id => !AgentCatalogue.RequiresAdultChat(id)).ToArray(),
            }).ToArray();
    }
}
