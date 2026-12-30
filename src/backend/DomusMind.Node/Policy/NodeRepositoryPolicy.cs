using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Policy;

public sealed record NodeRepositoryPolicy(int Version, bool Enabled, string Profile, Guid WorkspaceId, string EngineVersion, string EngineSha256);
public sealed record NodeRepositoryPolicyState(bool Allowed, Guid WorkspaceId, string Hash);

[SupportedOSPlatform("linux")]
public static class NodeRepositoryPolicyLoader
{
    public static NodeRepositoryPolicyState Load(string? path, uint administrator = 0)
    {
        try
        {
            if (path is null || !UnixFileOwnership.IsAdministratorFile(path, administrator, executable: false)
                || new FileInfo(path).Length > 4096) return new(false, Guid.Empty, "");
            var bytes = File.ReadAllBytes(path);
            var policy = JsonSerializer.Deserialize(bytes, NodeRepositoryPolicyJson.Default.NodeRepositoryPolicy);
            var allowed = policy is { Version: 1, Enabled: true } && policy.WorkspaceId != Guid.Empty
                && policy.Profile == RepositoryPreparationProtocol.Profile && policy.EngineVersion == NodeExecutionProtocol.EngineVersion
                && policy.EngineSha256 == NodeExecutionProtocol.EngineSha256;
            return new(allowed, policy?.WorkspaceId ?? Guid.Empty, Convert.ToHexStringLower(SHA256.HashData(bytes)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return new(false, Guid.Empty, "");
        }
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(NodeRepositoryPolicy))]
internal sealed partial class NodeRepositoryPolicyJson : JsonSerializerContext;
