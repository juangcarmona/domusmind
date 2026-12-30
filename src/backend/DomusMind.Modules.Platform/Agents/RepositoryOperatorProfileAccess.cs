using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Skills;
using DomusMind.Modules.Platform.Queue;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Agents;

internal sealed class RepositoryOperatorProfileAccess(IPlatformOperators operators, IOptionsMonitor<OperatorNodeOptions> options,
    IOptions<AgentBudgetOptions> budget)
    : IRepositoryOperatorProfile
{
    public RepositoryOperatorProfile? Current(Guid ownerAccountId)
    {
        var profile = options.CurrentValue;
        return ownerAccountId != Guid.Empty && operators.IsOperator(ownerAccountId) && profile.OwnerAccountId == ownerAccountId
            && profile.NodeId != Guid.Empty && profile.RepositoryRevision != Guid.Empty
            && budget.Value.ModelCalls > 0 && budget.Value.Tokens > 0
            ? new(ownerAccountId, profile.NodeId, profile.RepositoryRevision, budget.Value.ModelCalls, budget.Value.Tokens) : null;
    }
}
