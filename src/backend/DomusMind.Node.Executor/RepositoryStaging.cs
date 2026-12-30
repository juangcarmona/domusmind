using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

[SupportedOSPlatform("linux")]
internal static class RepositoryStaging
{
    internal static async Task<string> CreateAsync(LauncherConfiguration config, LocalExecutionMessage start,
        RepositoryInstallation installation, CancellationToken ct)
    {
        var directory = FixedContainerPlan.DirectoryPath(config, start.ExecutionId);
        if (Path.Exists(directory)) throw new IOException("Existing preparation requires reconciliation.");
        ExecutionDirectory.EnsurePrivate(directory);
        await LauncherStaging.CopyAsync(config.EngineBinary, Path.Combine(directory, "opencode"), NodeExecutionProtocol.EngineSha256, 512L * 1024 * 1024, ct);
        await LauncherStaging.CopyAsync(config.WorkerBinary, Path.Combine(directory, "worker"), config.WorkerSha256, 64L * 1024 * 1024, ct);
        await WriteAsync(directory, "preparation.json", JsonSerializer.SerializeToUtf8Bytes(
            new RepositoryWorkerInput(start.Question!, installation.Source, start.ExecutionId), RepositoryPreparationJson.Default.RepositoryWorkerInput), ct);
        await WriteAsync(directory, "question.json", JsonSerializer.SerializeToUtf8Bytes(new RepositoryEngineQuestion(
            start.Question!, installation.Source.AllowedPaths, installation.Source.RepositoryFullName, installation.Source.BaseRevision),
            RepositoryPreparationJson.Default.RepositoryEngineQuestion), ct);
        await WriteAsync(directory, "tests.mjs", installation.Recipe, ct);
        ExecutionDirectory.Flush(directory);
        ExecutionDirectory.Flush(config.StateDirectory);
        return directory;
    }

    private static async Task WriteAsync(string directory, string name, byte[] bytes, CancellationToken ct)
    {
        var path = Path.Combine(directory, name);
        await using (var file = LauncherStaging.Create(path))
        {
            await file.WriteAsync(bytes, ct);
            file.Flush(flushToDisk: true);
        }
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
    }
}
