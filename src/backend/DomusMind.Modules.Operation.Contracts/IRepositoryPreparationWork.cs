namespace DomusMind.Modules.Operation.Contracts;

public interface IRepositoryPreparationWork
{
    Task<RepositoryPreparationWorkState?> ReadAsync(Guid rootWorkId, Guid preparationId, Guid ownerAccountId, CancellationToken ct);
}
public sealed record RepositoryPreparationWorkState(string Status, bool Cancelled, DateTimeOffset DeadlineAt, string? OutcomeCode);

public sealed record RepositoryPreparationProfile(Guid Revision, Guid NodeId, string NodeName, string? RepositoryFullName,
    long? RepositoryId, string? BaseRevision, string EngineVersion, bool Ready);
public sealed record RepositoryPreparationProgressView(long Sequence, string State, DateTimeOffset ObservedAt, DateTimeOffset ReceivedAt);
public sealed record RepositoryPreparationChangeView(string Path, string Kind, string? Before, string? After);
public sealed record RepositoryPreparationReview(string ArtifactSha256, IReadOnlyList<RepositoryPreparationChangeView> Changes,
    IReadOnlyList<string> UntrackedPaths, string TestOutcome, string? TestCommand, int? TestExitCode,
    DateTimeOffset? TestStartedAt, DateTimeOffset? TestFinishedAt, string? TestOutputSha256, string? UnverifiedEngineClaims);
public sealed record RepositoryPreparationRequestView(RepositoryPreparationPreview Preview, string Status, Guid? ExecutionId,
    bool ProcessStopped, IReadOnlyList<RepositoryPreparationProgressView> Progress, RepositoryPreparationReview? Review);
