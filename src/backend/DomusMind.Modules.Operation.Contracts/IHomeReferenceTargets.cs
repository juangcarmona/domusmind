namespace DomusMind.Modules.Operation.Contracts;

public sealed record HomeReferenceTarget(Guid ConnectionId, string Home, string EntityId);

/// <summary>Finds current, readable catalogue entries without asking Home Assistant for any readings.</summary>
public interface IHomeReferenceTargets
{
    Task<HomeReferenceTarget?> FindUniqueAsync(Guid family, Guid account, string kind, string home, CancellationToken ct);
    Task<HomeReferenceTarget?> FindCurrentAsync(Guid family, Guid account, Guid connection, string entityId, string kind, CancellationToken ct);
}
