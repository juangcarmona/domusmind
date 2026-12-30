namespace DomusMind.Modules.Operation.Contracts;

/// <summary>Rechecks confirmed source, profile, policy, budget and node permission for a single root; availability is not authority.</summary>
public interface IRepositoryPreparationAuthority
{
    Task<ConfirmedRepositoryPreparation?> CurrentAsync(Guid preparationId, Guid rootWorkId, Guid ownerAccountId,
        Guid nodeId, Guid profileRevision, string specificationDigest, CancellationToken ct);
}
