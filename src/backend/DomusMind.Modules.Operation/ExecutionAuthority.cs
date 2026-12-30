using DomusMind.Agents.Contracts;
using DomusMind.Node.Protocol;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Operation;

internal static class ExecutionAuthority
{
    internal static async Task<bool> IsCurrentAsync(NodeExecution execution, IAgentAuthority authority, IWorkLeases leases,
        OperatorNodeExecutionAccess access, CancellationToken ct)
    {
        if (!await leases.IsCurrentAsync(execution.RootWorkId, execution.RootGeneration, ct)) return false;
        var derived = await authority.DeriveAsync(new(execution.RootWorkId, execution.RootGeneration), ct);
        if (derived.Principal is not { } principal || principal.ItemId != execution.RootWorkId
            || principal.RootId != execution.RootWorkId || principal.MemberId != execution.OwnerId
            || principal.OperatorNodeId != execution.TargetNodeId || execution.TargetNodeId != execution.ExecutorNodeId) return false;
        return execution.ProfileId switch
        {
            NodeExecutionProtocol.Profile => principal.Kind == IsolatedNodeWork.Kind && principal.MayUse(IsolatedNodeWork.Tool)
                && await access.CanExecuteAsync(execution.ExecutorNodeId, ct),
            RepositoryPreparationProtocol.Profile => principal.Kind == RepositoryPreparationWork.Kind
                && principal.RepositoryPreparationId is not null && principal.MayUse(RepositoryPreparationWork.Tool),
            RepositoryApplicationProtocol.Profile => principal.Kind == RepositoryApplicationWork.Kind
                && principal.RepositoryApplicationId is not null && principal.MayUse(RepositoryApplicationWork.Tool),
            _ => false
        };
    }
}
