using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal sealed class HomeEntityChanges(OperationDbContext db, IHomeMembers members)
{
    internal async Task<HomeAssistantConnection> LoadAsync(
        Guid familyId, Guid userId, Guid connectionId, string entityId, long expectedRevision, CancellationToken cancellationToken)
    {
        var connection = await LoadAsync(familyId, userId, connectionId, cancellationToken);
        if (!connection.Entities.Any(x => x.EntityId == entityId))
            throw new OperationException(OperationCodes.HomeEntityNotFound);
        EnsureRevision(connection, expectedRevision);
        return connection;
    }

    internal async Task<HomeAssistantConnection> LoadAsync(
        Guid familyId, Guid userId, Guid connectionId, CancellationToken cancellationToken)
    {
        if (await members.FindLinkedAsync(familyId, userId, cancellationToken) is not { IsManager: true })
            throw new OperationException(OperationCodes.NotAManager);

        var connection = await db.HomeAssistantConnections.Include(x => x.Entities)
            .SingleOrDefaultAsync(x => x.Id == connectionId && x.AssignedFamilyId == familyId, cancellationToken)
            ?? throw new OperationException(OperationCodes.HomeNotFound);

        return connection;
    }

    internal static void EnsureRevision(HomeAssistantConnection connection, long expectedRevision)
    {
        if (connection.Revision != expectedRevision)
            throw new OperationException(OperationCodes.HomeRevisionChanged);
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
