using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Operation;

/// <summary>Permission stays separate from readiness, so an offline executor does not erase its private history.</summary>
internal sealed class OperatorNodeExecutionAccess(OperationDbContext db, OperatorNodeReadAccess readings,
    IOptionsMonitor<OperationOptions> options, TimeProvider time) : IOperatorNodeExecutionAccess
{
    internal string ModelName => options.CurrentValue.IsolatedDiagnosisModel;

    public async Task<bool> CanExecuteAsync(Guid nodeId, CancellationToken ct)
    {
        if (!options.CurrentValue.IsolatedDiagnosisEnabled || string.IsNullOrWhiteSpace(ModelName) || ModelName.Length > 200
            || ModelName.Any(char.IsControl) || !await readings.CanReadAsync(nodeId, ct)) return false;
        var capability = await db.Capabilities.AsNoTracking().SingleOrDefaultAsync(c => c.Id == NodeExecutionProtocol.Profile, ct);
        var grant = await db.Grants.AsNoTracking().SingleOrDefaultAsync(g => g.NodeId == nodeId && g.CapabilityId == NodeExecutionProtocol.Profile, ct);
        return capability is { Kind: CapabilityKind.Execution } && grant is not null && grant.IsUsableFor(capability);
    }

    public async Task<OperatorNodeExecutionState?> ReadAsync(Guid rootWorkId, Guid ownerId, CancellationToken ct)
    {
        var execution = await db.Executions.AsNoTracking().Include(e => e.Progress)
            .SingleOrDefaultAsync(e => e.RootWorkId == rootWorkId && e.OwnerId == ownerId, ct);
        if (execution is null) return null;
        var state = execution.EffectiveState(time.GetUtcNow());
        var expired = state != execution.State;
        var stopped = execution.ProcessStopped || expired && execution.State == ExecutionState.Queued;
        return new(execution.Id, state.ToString(), execution.StopRequested || expired, stopped,
            execution.LeaseUntil, execution.TargetNodeId, execution.ExecutorNodeId, execution.EngineVersion, execution.EvidenceJson,
            state == ExecutionState.Succeeded && execution.ProcessStopped ? execution.Interpretation : null,
            execution.Progress.OrderBy(p => p.Sequence).Select(p => new OperatorNodeExecutionProgress(
                p.Sequence, p.State.ToString(), p.ObservedAt, p.ReceivedAt)).ToArray(), execution.StopConfirmedAt);
    }

    internal static bool IsReady(OperationNode node, DateTimeOffset now) => node.ExecutionReady
        && node.ExecutionProfile == NodeExecutionProtocol.Profile && node.ExecutionEngineVersion == NodeExecutionProtocol.EngineVersion
        && node.ExecutionEngineSha256 == NodeExecutionProtocol.EngineSha256
        && node.ExecutionSeenAt is { } seen && seen <= now && now - seen < TimeSpan.FromSeconds(NodeExecutionProtocol.ReadinessSeconds);
}
