using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal sealed class AssignedHomeReader(OperationDbContext db) : IAssignedHomeReader
{
    public Task<bool> IsAssignedAsync(Guid familyId, Guid homeId, CancellationToken cancellationToken) =>
        db.HomeAssistantConnections.AsNoTracking().AnyAsync(
            connection => connection.AssignedFamilyId == familyId && connection.HomeId == homeId, cancellationToken);
}
