using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Policy;

public sealed record NodeApplicationPolicy(int Version, bool Enabled, string Profile, Guid TargetId, string Operation);
public sealed record NodeApplicationPolicyState(bool Allowed, Guid TargetId, string Hash);
[SupportedOSPlatform("linux")]
public static class NodeApplicationPolicyLoader
{
    public static NodeApplicationPolicyState Load(string? path, uint administrator = 0)
    {
        try
        {
            if (path is null || !UnixFileOwnership.IsAdministratorFile(path, administrator, executable: false)
                || new FileInfo(path).Length > 4096) return new(false, Guid.Empty, "");
            var bytes = File.ReadAllBytes(path);
            var p = JsonSerializer.Deserialize(bytes, NodeApplicationPolicyJson.Default.NodeApplicationPolicy);
            return new(p is { Version: 1, Enabled: true } && p.TargetId != Guid.Empty && p.Profile == RepositoryApplicationProtocol.Profile
                && p.Operation == RepositoryApplicationProtocol.Operation, p?.TargetId ?? Guid.Empty, Convert.ToHexStringLower(SHA256.HashData(bytes)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        { return new(false, Guid.Empty, ""); }
    }
}
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(NodeApplicationPolicy))]
internal sealed partial class NodeApplicationPolicyJson : JsonSerializerContext;
