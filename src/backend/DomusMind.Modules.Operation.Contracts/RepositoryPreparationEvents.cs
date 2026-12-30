using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.Operation.Events;

/// <summary>Append-only attribution; private question/source bodies never enter event payloads.</summary>
public sealed record RepositoryPreparationProposed(Guid PreparationId, Guid OwnerAccountId, Guid NodeId,
    string SpecificationDigest, DateTime OccurredAtUtc) : IDomainEvent;

public sealed record RepositoryPreparationConfirmed(Guid PreparationId, Guid RootWorkId, Guid OwnerAccountId, Guid NodeId,
    Guid ProfileRevision, string SpecificationDigest, DateTimeOffset WorkNotAfter, DateTime OccurredAtUtc) : IDomainEvent;

public sealed record RepositoryPreparationCaptured(Guid PreparationId, Guid ExecutionId, string ArtifactSha256,
    DateTime OccurredAtUtc) : IDomainEvent;
