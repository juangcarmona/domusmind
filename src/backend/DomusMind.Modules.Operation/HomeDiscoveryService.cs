using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal interface IHomeDiscoveryAdapter
{
    Task<IReadOnlyCollection<string>> DiscoverAsync(Guid connectionId, CancellationToken cancellationToken);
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
