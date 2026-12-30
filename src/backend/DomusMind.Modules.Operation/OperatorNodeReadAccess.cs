using DomusMind.Agents.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Rechecks the enabled node and all reviewed grants of the closed diagnostic profile.</summary>
internal sealed class OperatorNodeReadAccess(OperationDbContext db) : IOperatorNodeAccess
{
    public Task<string?> NameAsync(Guid nodeId, CancellationToken ct) =>
        db.Nodes.AsNoTracking().Where(node => node.Id == nodeId).Select(node => (string?)node.Name).SingleOrDefaultAsync(ct);

    public async Task<bool> CanReadAsync(Guid nodeId, CancellationToken ct)
    {
        if (!await db.Nodes.AsNoTracking().AnyAsync(node => node.Id == nodeId && node.State == NodeState.Enabled, ct)) return false;
        foreach (var id in OperatorNodeWork.Readings)
        {
            var capability = await db.Capabilities.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);
            var grant = await db.Grants.AsNoTracking().SingleOrDefaultAsync(g => g.NodeId == nodeId && g.CapabilityId == id, ct);
            if (capability is null || capability.Kind != CapabilityKind.Reading || grant is null || !grant.IsUsableFor(capability)) return false;
        }
        return true;
    }
}
