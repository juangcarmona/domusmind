using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Skills;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Agents;

internal sealed class RepositoryOperatorProfileAccess(IPlatformOperators operators, IOptionsMonitor<OperatorNodeOptions> options)
    : IRepositoryOperatorProfile
{
    public RepositoryOperatorProfile? Current(Guid ownerAccountId)
    {
        var profile = options.CurrentValue;
        return ownerAccountId != Guid.Empty && operators.IsOperator(ownerAccountId) && profile.OwnerAccountId == ownerAccountId
            && profile.NodeId != Guid.Empty && profile.RepositoryRevision != Guid.Empty
            ? new(ownerAccountId, profile.NodeId, profile.RepositoryRevision) : null;
    }
}
