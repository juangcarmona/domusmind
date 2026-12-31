using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>
/// What proposing, confirming and requesting a change share. The change text is built only from the node name, the catalogue
/// entry and the catalogue arguments, so the operator confirms exactly what will be queued and nothing else can be queued.
/// </summary>
internal static class ChangeText
{
    public sealed record Prepared(OperationNode Node, Capability Capability, string Text, string ParametersJson);

    public static async Task<Prepared> PrepareAsync(
        OperationDbContext db, Guid nodeId, string capabilityId, IReadOnlyDictionary<string, string> arguments, CancellationToken cancellationToken)
    {
        var capability = await GrantCheck.CapabilityAsync(db, capabilityId, cancellationToken);
        if (capability.Kind != CapabilityKind.Action || capability.Id == NodeCatalogue.RecipeApply)
        {
            throw new OperationException(OperationCodes.NotAnAction);
        }

        var node = await GrantCheck.EnabledNodeAsync(db, nodeId, cancellationToken);
        if (!await GrantCheck.IsUsableAsync(db, node.Id, capability, cancellationToken))
        {
            throw new OperationException(OperationCodes.GrantNotUsable);
        }

        GrantCheck.EnsureArguments(capability.Id, arguments);
        return new Prepared(node, capability, Describe(node.Name, capability.Id, arguments), Canonical(arguments));
    }

    public static string Canonical(IReadOnlyDictionary<string, string> arguments) =>
        System.Text.Json.JsonSerializer.Serialize(arguments.OrderBy(a => a.Key, StringComparer.Ordinal).ToDictionary());

    public static string Describe(string nodeName, string capabilityId, IReadOnlyDictionary<string, string> arguments) =>
        capabilityId == NodeCatalogue.RestartService
            ? $"Restart the service \"{arguments[NodeCatalogue.UnitArgument]}\" on node \"{nodeName}\"."
            : $"Run \"{capabilityId}\" on node \"{nodeName}\" with {string.Join(", ", arguments.OrderBy(a => a.Key, StringComparer.Ordinal).Select(a => $"{a.Key} = \"{a.Value}\""))}.";
}
