using System.Text.Json;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Operation;

/// <summary>Current permission is distinct from freshness; an offline node must not erase the operator's review history.</summary>
internal sealed class OperatorRepositoryAccess(OperationDbContext db, IOptionsMonitor<OperationOptions> options, TimeProvider clock)
{
    internal string ModelName => options.CurrentValue.RepositoryPreparationModel;
    internal async Task<bool> PermittedAsync(Guid nodeId, CancellationToken ct)
    {
        if (!options.CurrentValue.RepositoryPreparationEnabled || ModelName is not { Length: > 0 and <= 200 }
            || string.IsNullOrWhiteSpace(ModelName) || ModelName.Any(char.IsControl)
            || !await db.Nodes.AsNoTracking().AnyAsync(n => n.Id == nodeId && n.State == NodeState.Enabled, ct)) return false;
        var capability = await db.Capabilities.AsNoTracking().SingleOrDefaultAsync(c => c.Id == RepositoryPreparationProtocol.Profile, ct);
        var grant = await db.Grants.AsNoTracking().SingleOrDefaultAsync(g => g.NodeId == nodeId && g.CapabilityId == RepositoryPreparationProtocol.Profile, ct);
        return capability is { Kind: CapabilityKind.Execution } && grant is not null && grant.IsUsableFor(capability);
    }

    internal async Task<RepositoryEnrollment?> EnrollmentAsync(Guid nodeId, CancellationToken ct, bool requireFresh = true)
    {
        if (!await PermittedAsync(nodeId, ct)) return null;
        var node = await db.Nodes.AsNoTracking().SingleAsync(n => n.Id == nodeId, ct);
        var now = clock.GetUtcNow();
        if (!node.RepositoryReady || !RepositoryWorkspaceRules.Hex(node.RepositoryPolicyHash, 64) || !RepositoryWorkspaceRules.Hex(node.RepositoryRuntimeHash, 64) || node.RepositoryWorkspaceJson is null
            || requireFresh && (node.RepositorySeenAt is not { } seen || seen > now
                || now - seen >= TimeSpan.FromSeconds(NodeExecutionProtocol.ReadinessSeconds))) return null;
        try
        {
            var workspace = JsonSerializer.Deserialize(node.RepositoryWorkspaceJson, RepositoryPreparationJson.Default.RepositoryWorkspaceMetadata);
            return RepositoryWorkspaceRules.Valid(workspace) ? new(nodeId, node.Name, node.RepositoryPolicyHash!, node.RepositoryRuntimeHash!, workspace!, ModelName) : null;
        }
        catch (JsonException) { return null; }
    }
}

internal sealed record RepositoryEnrollment(Guid NodeId, string NodeName, string PolicyHash, string RuntimeHash, RepositoryWorkspaceMetadata Workspace, string ModelName);
