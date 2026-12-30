using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Skills;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Agents;

internal sealed class ApplicationOperatorProfileAccess(IPlatformOperators operators, IOptionsMonitor<OperatorNodeOptions> options)
    : IRepositoryApplicationProfile
{
    public ApplicationOperatorProfile? Current(Guid ownerAccountId)
    {
        var p = options.CurrentValue;
        return ownerAccountId != Guid.Empty && operators.IsOperator(ownerAccountId) && p.OwnerAccountId == ownerAccountId
            && p.NodeId != Guid.Empty && p.ApplicationRevision != Guid.Empty ? new(ownerAccountId, p.NodeId, p.ApplicationRevision) : null;
    }
}
