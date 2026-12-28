using System.Text.Json.Serialization;

namespace DomusMind.Node.Policy;

/// <summary>One listed reading or action with the only arguments it may run with.</summary>
public sealed record PolicyEntry(string Id, Dictionary<string, string>? Arguments);

/// <summary>The local policy file: what this machine allows, whatever the core grants (ADR-0019).</summary>
public sealed record NodePolicy(string Version, List<PolicyEntry> Readings, List<PolicyEntry> Actions);

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(NodePolicy))]
internal sealed partial class NodePolicyJson : JsonSerializerContext
{
}
