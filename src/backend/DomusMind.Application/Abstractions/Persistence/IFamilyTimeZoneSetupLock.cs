namespace DomusMind.Application.Abstractions.Persistence;

/// <summary>Serializes the first confirmation of a household time zone against concurrent access and membership changes.</summary>
public interface IFamilyTimeZoneSetupLock
{
    Task<IFamilyTimeZoneSetupTransaction> BeginAsync(Guid familyId, Guid userId, CancellationToken ct);
}

public interface IFamilyTimeZoneSetupTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}
