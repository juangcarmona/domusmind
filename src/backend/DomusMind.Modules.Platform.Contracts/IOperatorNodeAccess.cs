namespace DomusMind.Modules.Platform.Contracts;

/// <summary>Operation's current admission for the fixed read-only diagnostic profile. Grants no machine-change authority.</summary>
public interface IOperatorNodeAccess
{
    Task<bool> CanReadAsync(Guid nodeId, CancellationToken cancellationToken);
    Task<string?> NameAsync(Guid nodeId, CancellationToken cancellationToken);
}

public sealed record OperatorSuricataProfile(Guid Revision, Guid NodeId, string Agent, string NodeName);
public sealed record NewOperatorQuestion(string Text, Guid RequestId, Guid Revision);
public sealed record OperatorQuestionAccepted(Guid Id);
public sealed record OperatorQuestionView(Guid Id, string Question, string Status, string? Answer, string? OutcomeCode);
