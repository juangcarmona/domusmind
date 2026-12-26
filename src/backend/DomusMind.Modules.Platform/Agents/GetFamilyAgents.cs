using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Platform.Agents;

internal sealed record GetFamilyAgentsQuery : IQuery<IReadOnlyList<FamilyAgentModel>?>;

internal sealed class GetFamilyAgents(ICurrentUser user, IUserFamilyAccessReader households)
    : IQueryHandler<GetFamilyAgentsQuery, IReadOnlyList<FamilyAgentModel>?>
{
    public async Task<IReadOnlyList<FamilyAgentModel>?> Handle(GetFamilyAgentsQuery query, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } userId || await households.GetFamilyIdForUserAsync(userId, cancellationToken) is null)
            return null;

        return AgentCatalogue.GetFamilyAgents();
    }
}
