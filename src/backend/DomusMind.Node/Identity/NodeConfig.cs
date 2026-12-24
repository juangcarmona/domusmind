using System.Text.Json.Serialization;

namespace DomusMind.Node.Identity;

/// <summary>The node's own configuration file: where the core is, which anchor to trust and where its files live.</summary>
public sealed record NodeConfig(
    string NodeName,
    string CoreUrl,
    string TrustAnchorPath,
    string CertificatePath,
    string PrivateKeyPath,
    string PolicyPath,
    string StateDirectory,
    string MetricsDirectory);

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(NodeConfig))]
internal sealed partial class NodeConfigJson : JsonSerializerContext
{
}

public static class NodeConfigLoader
{
    public static NodeConfig? Load(string path) => throw new NotImplementedException();
}
