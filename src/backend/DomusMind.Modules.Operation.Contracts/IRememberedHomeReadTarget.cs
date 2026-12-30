namespace DomusMind.Modules.Operation.Contracts;

/// <summary>Resolves an active private reference. The caller still applies the current home-reading policy.</summary>
public interface IRememberedHomeReadTarget
{
    Task<HomeReferenceTarget?> ResolveAsync(Guid family, Guid account, Guid reference, CancellationToken ct);
}
