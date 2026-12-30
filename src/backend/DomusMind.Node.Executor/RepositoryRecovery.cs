using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Recovery only stops and collects the existing workspace. It cannot run the CLI or tests again.</summary>
[SupportedOSPlatform("linux")]
internal static class RepositoryRecovery
{
    internal static bool IsPreparation(LauncherConfiguration config, Guid id) =>
        File.Exists(Path.Combine(FixedContainerPlan.DirectoryPath(config, id), "preparation.json"));

    internal static async Task<bool> StopAsync(LauncherConfiguration config, Guid id, CancellationToken ct)
    {
        var engine = await LauncherRuntime.StopAsync(config, id, ct, RepositoryPreparationProtocol.Profile);
        var tests = await RepositoryTestRunner.StopAsync(config, id, ct);
        return engine && tests;
    }

    internal static async Task<string?> CaptureAsync(LauncherConfiguration config, Guid id, string? claims, CancellationToken ct)
    {
        var directory = FixedContainerPlan.DirectoryPath(config, id);
        var path = Path.Combine(directory, "artifact.json");
        if (File.Exists(path))
        {
            var saved = JsonSerializer.Deserialize(RepositoryInstallation.ReadBounded(path, RepositoryPreparationProtocol.MaximumArtifactBytes),
                RepositoryPreparationJson.Default.RepositoryPreparationArtifact);
            if (saved?.ExecutionId != id) throw new InvalidDataException("Retained artifact identity differs.");
            return RepositoryArtifact.Digest(saved);
        }
        var sourcePath = Path.Combine(directory, "preparation.json");
        if (!File.Exists(sourcePath)) return null;
        if (!await StopAsync(config, id, ct)) throw new IOException("Preparation termination remains unconfirmed.");
        var input = JsonSerializer.Deserialize(RepositoryInstallation.ReadBounded(sourcePath, 4 * 1024 * 1024),
            RepositoryPreparationJson.Default.RepositoryWorkerInput) ?? throw new InvalidDataException("Preparation source is unavailable.");
        var files = await RepositoryCapture.ReadAsync(config, id, input.Source, ct);
        var test = RepositoryTestRunner.Read(config, id, input.Source.TestRecipeSha256);
        var artifact = RepositoryArtifact.Capture(id, input.Source, RepositorySnapshot.Digest(input.Source), files, test, claims);
        return await RepositoryCapture.RetainAsync(config, artifact, ct);
    }
}
