using System.Text.Json;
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
    string MetricsDirectory,
    NodeExecutionConfiguration? Execution = null);

/// <summary>Optional local execution wiring. Absence preserves the ordinary reading/action node.</summary>
public sealed record NodeExecutionConfiguration(string PolicyPath, string LauncherSocketPath, uint LauncherUserId = 0,
    string? RepositoryPolicyPath = null, string? ApplicationPolicyPath = null);

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(NodeConfig))]
internal sealed partial class NodeConfigJson : JsonSerializerContext
{
}

/// <summary>Reads the configuration read-only. A missing, malformed or incomplete file, or a core address that is not https, gives null.</summary>
public static class NodeConfigLoader
{
    public static NodeConfig? Load(string path)
    {
        try
        {
            var config = JsonSerializer.Deserialize(File.ReadAllBytes(path), NodeConfigJson.Default.NodeConfig);
            return config is not null && IsComplete(config) ? config : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private static bool IsComplete(NodeConfig config) =>
        Uri.TryCreate(config.CoreUrl, UriKind.Absolute, out var core) && core.Scheme == Uri.UriSchemeHttps
        && new[] { config.NodeName, config.TrustAnchorPath, config.CertificatePath, config.PrivateKeyPath, config.PolicyPath, config.StateDirectory, config.MetricsDirectory }
            .All(value => !string.IsNullOrWhiteSpace(value))
        && (config.Execution is null || config.Execution.LauncherUserId != 10000
            && Absolute(config.Execution.PolicyPath) && Absolute(config.Execution.LauncherSocketPath)
            && System.Text.Encoding.UTF8.GetByteCount(config.Execution.LauncherSocketPath) <= 100
            && (config.Execution.RepositoryPolicyPath is null || Absolute(config.Execution.RepositoryPolicyPath))
            && (config.Execution.ApplicationPolicyPath is null || Absolute(config.Execution.ApplicationPolicyPath)));

    private static bool Absolute(string? path) => path is { Length: > 0 and <= 240 }
        && Path.IsPathFullyQualified(path) && !path.Any(char.IsControl) && Path.GetFullPath(path) == path;
}
