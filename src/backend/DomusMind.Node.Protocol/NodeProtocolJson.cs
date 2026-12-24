using System.Text.Json;
using System.Text.Json.Serialization;

namespace DomusMind.Node.Protocol;

/// <summary>Source-generated JSON for the wire records (Native AOT: no reflection). Unknown members are refused.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(NodeRequest))]
[JsonSerializable(typeof(NodeResult))]
[JsonSerializable(typeof(PolicyInfo))]
[JsonSerializable(typeof(NodeEnrolment))]
[JsonSerializable(typeof(NodeRequest[]))]
public sealed partial class NodeProtocolJson : JsonSerializerContext
{
}
