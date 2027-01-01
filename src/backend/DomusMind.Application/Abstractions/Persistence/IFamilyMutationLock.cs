namespace DomusMind.Application.Abstractions.Persistence;

/// <summary>Serializes household changes that depend on current membership and access.</summary>
public interface IFamilyMutationLock
{
    Task<IFamilyMutationTransaction> BeginAsync(Guid familyId, Guid userId, CancellationToken ct);
}

public interface IFamilyMutationTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}
