using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.Operation.Events;

public sealed record RepositoryApplicationProposed(Guid ApplicationId, Guid OwnerAccountId, Guid NodeId,
    string SpecificationDigest, DateTime OccurredAtUtc) : IDomainEvent;
public sealed record RepositoryApplicationConfirmed(Guid ApplicationId, Guid RootWorkId, Guid OwnerAccountId, Guid NodeId,
    Guid ProfileRevision, string SpecificationDigest, DateTimeOffset WorkNotAfter, DateTime OccurredAtUtc) : IDomainEvent;
public sealed record RepositoryApplicationObserved(Guid ApplicationId, Guid ExecutionId, string ReceiptSha256,
    DateTime OccurredAtUtc) : IDomainEvent;
