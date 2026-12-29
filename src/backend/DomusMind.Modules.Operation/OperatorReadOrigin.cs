using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Operation;

internal static class OperatorReadOrigin
{
    public static string For(AgentPrincipal agent) => $"suricata:{agent.ItemId:N}:{agent.Generation}";

    public static async Task<bool> IsCurrentAsync(string origin, Guid nodeId, IAgentAuthority? authority, CancellationToken ct)
    {
        if (!origin.StartsWith("suricata:", StringComparison.Ordinal)) return true;
        var fields = origin.Split(':');
        if (fields.Length != 3 || !Guid.TryParseExact(fields[1], "N", out var work)
            || !int.TryParse(fields[2], out var generation) || authority is null) return false;
        var result = await authority.DeriveAsync(new(work, generation), ct);
        return result.Principal is { Kind: OperatorNodeWork.Kind } principal && principal.OperatorNodeId == nodeId
            && principal.MayUse(OperatorNodeWork.ReadTool);
    }
}
