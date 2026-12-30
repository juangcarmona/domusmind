using System.Text.Json.Serialization;

namespace DomusMind.Modules.Operation.Contracts;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record NewRepositoryApplication(Guid RequestId, Guid PreparationId, Guid Revision, string ArtifactSha256);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ConfirmRepositoryApplication(string SpecificationDigest);
public sealed record RepositoryApplicationScope(Guid PreparationId, Guid PreparationExecutionId, string ArtifactSha256,
    Guid NodeId, string NodeName, Guid ProfileRevision, Guid TargetId, Guid TargetRevision, string TargetLabel,
    string RepositoryFullName, long RepositoryId, string BaseRevision, string SourcePath, string BeforeSha256, string AfterSha256,
    string Before, string After, string Operation, string PolicySha256, string RuntimeSha256, string CapabilitySha256,
    int DeliverySeconds, int RuntimeSeconds, int MaximumFileBytes);
public sealed record RepositoryApplicationPreview(Guid Id, string SpecificationDigest, DateTimeOffset ExpiresAt,
    RepositoryApplicationScope Scope, bool Confirmed, Guid? RootWorkId);
public sealed record RepositoryApplicationAccepted(Guid Id, Guid RootWorkId);
public sealed record RepositoryApplicationProfile(Guid Revision, Guid NodeId, string NodeName, bool Ready);
public sealed record RepositoryApplicationObservation(string Outcome, bool OperationFinished, string? ObservedSha256,
    string? ObservedBaseRevision, DateTimeOffset ObservedAt);
public sealed record RepositoryApplicationRequestView(RepositoryApplicationPreview Preview, string Status, Guid? ExecutionId,
    bool ProcessStopped, RepositoryApplicationObservation? Observation);

public interface IRepositoryApplicationProfile
{
    ApplicationOperatorProfile? Current(Guid ownerAccountId);
}
public sealed record ApplicationOperatorProfile(Guid OwnerAccountId, Guid NodeId, Guid Revision);

public interface IConfirmedRepositoryApplications
{
    Task<ConfirmedRepositoryApplication?> ReadAsync(Guid applicationId, CancellationToken ct);
}
public sealed record ConfirmedRepositoryApplication(Guid Id, Guid RootWorkId, Guid OwnerAccountId, Guid NodeId,
    Guid ProfileRevision, string SpecificationDigest, DateTimeOffset WorkNotAfter);
public interface IRepositoryApplicationAuthority
{
    Task<ConfirmedRepositoryApplication?> CurrentAsync(Guid applicationId, Guid rootWorkId, Guid ownerAccountId,
        Guid nodeId, Guid profileRevision, string specificationDigest, CancellationToken ct);
}
public interface IRepositoryApplicationWork
{
    Task<RepositoryApplicationWorkState?> ReadAsync(Guid rootWorkId, Guid applicationId, Guid ownerAccountId, CancellationToken ct);
}
public sealed record RepositoryApplicationWorkState(string Status, bool Cancelled, DateTimeOffset DeadlineAt);
