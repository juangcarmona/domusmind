using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal sealed class HomeOperatorChanges(OperationDbContext db)
{
    internal const string ReadState = "read-state";
    // Version of the explicitly supported read-state operation. A new transport contract requires operator review again.
    internal const string ReadStateDefinition = "home-assistant-rest-state-v1";
    internal const string Catalogue = "entity-catalogue";
    internal const string CatalogueDefinition = "home-assistant-rest-entity-catalogue-v1";

    internal async Task<HomeAssistantConnection> LoadAsync(Guid connectionId, long? expectedRevision, CancellationToken cancellationToken)
    {
        if (expectedRevision is not >= 0)
            throw new OperationException(OperationCodes.HomeEntityChangeInvalid);
        var connection = await db.HomeAssistantConnections.Include(x => x.Operations).Include(x => x.Entities)
            .SingleOrDefaultAsync(x => x.Id == connectionId, cancellationToken)
            ?? throw new OperationException(OperationCodes.HomeNotFound);
        if (connection.Revision != expectedRevision)
            throw new OperationException(OperationCodes.HomeRevisionChanged);
        return connection;
    }

    internal async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new OperationException(OperationCodes.HomeRevisionChanged);
        }
    }
}
