using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

internal sealed record GetFamilyAgentsQuery : IQuery<IReadOnlyList<FamilyAgentModel>?>;

internal sealed class GetFamilyAgents(ICurrentUser user, IUserFamilyAccessReader households, WorkQueue queue)
    : IQueryHandler<GetFamilyAgentsQuery, IReadOnlyList<FamilyAgentModel>?>
{
    public async Task<IReadOnlyList<FamilyAgentModel>?> Handle(GetFamilyAgentsQuery query, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } userId || await households.GetFamilyIdForUserAsync(userId, cancellationToken) is not { } family)
            return null;

        return await queue.ReadFamilyAgentAvailabilityAsync(family, cancellationToken);
    }
}
