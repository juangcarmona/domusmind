namespace DomusMind.Modules.Operation.Contracts;

/// <summary>Trusted module read port. Private instructions are read after confirmation, never copied into domain events.</summary>
public interface IConfirmedRepositoryPreparations
{
    Task<ConfirmedRepositoryPreparation?> ReadAsync(Guid preparationId, CancellationToken ct);
}

public sealed record ConfirmedRepositoryPreparation(Guid Id, Guid RootWorkId, Guid OwnerAccountId, Guid NodeId,
    Guid ProfileRevision, string SpecificationDigest, DateTimeOffset WorkNotAfter, string Question);
