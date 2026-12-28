using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal interface IHomeDiscoveryAdapter
{
    Task<IReadOnlyCollection<string>> DiscoverAsync(Guid connectionId, CancellationToken cancellationToken);
}

/// <summary>Reads device classes only from the same authorized catalogue response used for discovery.</summary>
internal interface IHomeDeviceClassReader
{
    Task<IReadOnlyDictionary<string, string>> ReadDeviceClassesAsync(Guid connectionId, IReadOnlySet<string> candidateIds,
        CancellationToken cancellationToken);
}

internal sealed class HomeDiscoveryService(OperationDbContext db, IHomeDiscoveryAdapter adapter)
{
    public async Task DiscoverAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        var connection = await db.HomeAssistantConnections.Include(x => x.Entities)
            .SingleAsync(x => x.Id == connectionId, cancellationToken);
        var entities = await adapter.DiscoverAsync(connectionId, cancellationToken);
        connection.ObserveEntities(entities);
        await db.SaveChangesAsync(cancellationToken);
    }
}
