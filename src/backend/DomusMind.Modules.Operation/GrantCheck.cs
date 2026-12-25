using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>The checks queueing and claiming share, so a request is judged by one rule at both moments.</summary>
internal static class GrantCheck
{
    public static async Task<Capability> CapabilityAsync(OperationDbContext db, string capabilityId, CancellationToken cancellationToken) =>
        await db.Capabilities.SingleOrDefaultAsync(c => c.Id == capabilityId, cancellationToken)
        ?? throw new OperationException(OperationCodes.UnknownCapability);

    public static async Task<OperationNode> EnabledNodeAsync(OperationDbContext db, Guid nodeId, CancellationToken cancellationToken)
    {
        var node = await db.Nodes.SingleOrDefaultAsync(n => n.Id == nodeId, cancellationToken)
            ?? throw new OperationException(OperationCodes.NodeNotFound);
        return node.State == NodeState.Enabled ? node : throw new OperationException(OperationCodes.NodeNotEnabled);
    }

    public static async Task<bool> IsUsableAsync(OperationDbContext db, Guid nodeId, Capability capability, CancellationToken cancellationToken)
    {
        var grant = await db.Grants.SingleOrDefaultAsync(g => g.NodeId == nodeId && g.CapabilityId == capability.Id, cancellationToken);
        return grant is not null && grant.IsUsableFor(capability);
    }

    /// <summary>The arguments must be exactly the names the catalogue defines for the capability: no extra field, none missing.</summary>
    public static void EnsureArguments(string capabilityId, IReadOnlyDictionary<string, string> arguments)
    {
        var allowed = DomusMind.Node.Protocol.NodeCatalogue.ArgumentNames(capabilityId);
        if (arguments.Keys.Any(key => !allowed.Contains(key, StringComparer.Ordinal)))
        {
            throw new OperationException(OperationCodes.ArgumentNotAllowed);
        }

        if (allowed.Any(name => !arguments.TryGetValue(name, out var value) || string.IsNullOrWhiteSpace(value)))
        {
            throw new OperationException(OperationCodes.ArgumentMissing);
        }
    }
}
