using System.Text.Json;
using System.Text.Json.Serialization;
using System.Runtime.Versioning;
using DomusMind.Node.Execution;
using System.Text;

namespace DomusMind.Node.Executor;

/// <summary>Administrator-owned installation mapping. None of these paths exists in the node's request protocol.</summary>
internal sealed record LauncherConfiguration(int Version, bool Enabled, uint NodeUserId, string SocketPath, string StateDirectory,
    string EngineBinary, string WorkerBinary, string WorkerSha256, string CapacityReport, string StorageGuard,
    RepositoryLauncherConfiguration? Repository = null, ApplicationLauncherConfiguration? Application = null)
{
    [SupportedOSPlatform("linux")]
    internal static LauncherConfiguration? Load(string path)
    {
        try
        {
            if (!UnixFileOwnership.IsAdministratorFile(path, UnixPeerIdentity.CurrentUserId, executable: false)
                || new FileInfo(path).Length > 16384) return null;
            var value = JsonSerializer.Deserialize(File.ReadAllBytes(path), LauncherConfigurationJson.Default.LauncherConfiguration);
            return value is not null && value.Version == 1 && value.NodeUserId is not (0 or 10000)
                && new[] { value.SocketPath, value.StateDirectory, value.EngineBinary, value.WorkerBinary, value.CapacityReport, value.StorageGuard }.All(SafePath)
                && PathsFitUnixSockets(value) && (value.Repository is null || value.Repository.Valid())
                && (value.Application is null || value.Application.Valid())
                && value.WorkerSha256 is { Length: 64 } && value.WorkerSha256.All(char.IsAsciiHexDigit) ? value : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    internal static bool PathsFitUnixSockets(LauncherConfiguration value) => Encoding.UTF8.GetByteCount(value.SocketPath) <= 100
        && Encoding.UTF8.GetByteCount(Path.Combine(value.StateDirectory, new string('0', 32), "model.sock")) <= 100;

    internal static bool SafePath(string? path) => path is { Length: > 0 and <= 240 } && Path.IsPathFullyQualified(path)
        && path.All(c => !char.IsControl(c) && c != ',') && Path.GetFullPath(path) == path;
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(LauncherConfiguration))]
internal sealed partial class LauncherConfigurationJson : JsonSerializerContext;
