using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Runtime.Versioning;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Policy;

/// <summary>An independent local grant, never inferred from ordinary reading or action policy.</summary>
public sealed record NodeExecutionPolicy(int Version, bool Enabled, string Profile, string EngineVersion, string EngineSha256);

public sealed record NodeExecutionPolicyState(bool Allowed, string Hash);

[SupportedOSPlatform("linux")]
public static class NodeExecutionPolicyLoader
{
    public static NodeExecutionPolicyState Load(string path, PolicyState readings, uint administrator = 0)
    {
        try
        {
            if (!UnixFileOwnership.IsAdministratorFile(path, administrator, executable: false)
                || new FileInfo(path).Length > 4096) return new(false, string.Empty);
            var bytes = File.ReadAllBytes(path);
            var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            var policy = JsonSerializer.Deserialize(bytes, NodeExecutionPolicyJson.Default.NodeExecutionPolicy);
            var allowed = policy is { Version: 1, Enabled: true } && policy.Profile == NodeExecutionProtocol.Profile
                && policy.EngineVersion == NodeExecutionProtocol.EngineVersion && policy.EngineSha256 == NodeExecutionProtocol.EngineSha256
                && new[] { NodeCatalogue.Memory, NodeCatalogue.Load, NodeCatalogue.Uptime }.All(capability =>
                    PolicyGuard.Evaluate(new("local-execution-admission", "local-execution-admission", capability, []), readings.Policy).Allowed);
            return new(allowed, hash);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return new(false, string.Empty);
        }
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(NodeExecutionPolicy))]
internal sealed partial class NodeExecutionPolicyJson : JsonSerializerContext;
