using DomusMind.Agents.Contracts;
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
        return derived.Principal is { Kind: IsolatedNodeWork.Kind } principal && principal.MayUse(IsolatedNodeWork.Tool)
            && principal.ItemId == execution.RootWorkId && principal.RootId == execution.RootWorkId
            && principal.MemberId == execution.OwnerId && principal.OperatorNodeId == execution.TargetNodeId
            && execution.TargetNodeId == execution.ExecutorNodeId && await access.CanExecuteAsync(execution.ExecutorNodeId, ct);
    }
}
