namespace DomusMind.Modules.Platform.Contracts;

public sealed record KnowledgeIndexTarget(string OwningModule, string SourceId, string Version, Guid RebuildGeneration);
public sealed record KnowledgeIndexLease(Guid Id, int Generation, KnowledgeIndexTarget Target, int Attempt);

/// <summary>Internal document extraction work. Agent claims cannot consume these items.</summary>
public interface IKnowledgeIndexWork
{
    Task EnqueueAsync(KnowledgeIndexTarget target, CancellationToken cancellationToken);
    Task<KnowledgeIndexLease?> ClaimAsync(TimeSpan leaseDuration, CancellationToken cancellationToken);
    Task CompleteAsync(KnowledgeIndexLease lease, CancellationToken cancellationToken);
    Task FailAsync(KnowledgeIndexLease lease, string code, bool retryable, CancellationToken cancellationToken);
}
