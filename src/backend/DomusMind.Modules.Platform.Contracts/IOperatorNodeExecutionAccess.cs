namespace DomusMind.Modules.Platform.Contracts;

/// <summary>Operation's current permission and private outcome of the separate isolated diagnostic profile.</summary>
public interface IOperatorNodeExecutionAccess
{
    Task<bool> CanExecuteAsync(Guid nodeId, CancellationToken cancellationToken);
    Task<OperatorNodeExecutionState?> ReadAsync(Guid rootWorkId, Guid ownerId, CancellationToken cancellationToken);
}

public sealed record OperatorNodeExecutionState(Guid Id, string State, bool StopRequested, bool ProcessStopped,
    DateTimeOffset? LeaseUntil, Guid TargetNodeId, Guid ExecutorNodeId, string EngineVersion,
    string? EvidenceJson, string? Interpretation, IReadOnlyList<OperatorNodeExecutionProgress> Progress,
    DateTimeOffset? StopConfirmedAt = null);

public sealed record OperatorNodeExecutionProgress(long Sequence, string State, DateTimeOffset ObservedAt, DateTimeOffset ReceivedAt);

public sealed record OperatorIsolatedQuestionView(Guid Id, string Question, string Status,
    OperatorNodeExecutionState? Execution, string? OutcomeCode);
