using System.Text.Json;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Operation;

/// <summary>Independent application permission and a stable administrator enrollment. Availability is never authority.</summary>
internal sealed class OperatorApplicationAccess(OperationDbContext db, IOptionsMonitor<OperationOptions> options, TimeProvider clock)
{
    internal async Task<bool> PermittedAsync(Guid nodeId, CancellationToken ct)
    {
        if (!options.CurrentValue.RepositoryApplicationEnabled
            || !await db.Nodes.AsNoTracking().AnyAsync(n => n.Id == nodeId && n.State == NodeState.Enabled, ct)) return false;
        var capability = await db.Capabilities.AsNoTracking().SingleOrDefaultAsync(c => c.Id == RepositoryApplicationProtocol.Profile, ct);
        var grant = await db.Grants.AsNoTracking().SingleOrDefaultAsync(g => g.NodeId == nodeId && g.CapabilityId == RepositoryApplicationProtocol.Profile, ct);
        return capability is { Kind: CapabilityKind.Execution } && grant is not null && grant.IsUsableFor(capability);
    }

    internal async Task<ApplicationEnrollment?> EnrollmentAsync(Guid nodeId, CancellationToken ct, bool requireFresh = true)
    {
        if (!await PermittedAsync(nodeId, ct)) return null;
        var node = await db.Nodes.AsNoTracking().SingleAsync(n => n.Id == nodeId, ct);
        var now = clock.GetUtcNow();
        if (!node.ApplicationReady || !RepositoryWorkspaceRules.Hex(node.ApplicationPolicyHash, 64) || node.ApplicationTargetJson is null
            || requireFresh && (node.ApplicationSeenAt is not { } seen || seen > now
                || now - seen >= TimeSpan.FromSeconds(NodeExecutionProtocol.ReadinessSeconds))) return null;
        try
        {
            var target = JsonSerializer.Deserialize(node.ApplicationTargetJson, RepositoryApplicationJson.Default.RepositoryApplicationTarget);
            return RepositoryApplicationRules.Target(target) ? new(nodeId, node.Name, node.ApplicationPolicyHash!, target!) : null;
        }
        catch (JsonException) { return null; }
    }
}
internal sealed record ApplicationEnrollment(Guid NodeId, string NodeName, string PolicyHash, RepositoryApplicationTarget Target);
