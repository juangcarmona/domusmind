using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

[SupportedOSPlatform("linux")]
internal static class LauncherStaging
{
    internal static async Task<string> CreateAsync(LauncherConfiguration config, LocalExecutionMessage request, CancellationToken ct)
    {
        var directory = FixedContainerPlan.DirectoryPath(config, request.ExecutionId);
        if (Path.Exists(directory)) throw new IOException("Existing staging requires reconciliation.");
        ExecutionDirectory.EnsurePrivate(directory);
        await CopyAsync(config.EngineBinary, Path.Combine(directory, "opencode"), NodeExecutionProtocol.EngineSha256, 512L * 1024 * 1024, ct);
        await CopyAsync(config.WorkerBinary, Path.Combine(directory, "worker"), config.WorkerSha256, 64L * 1024 * 1024, ct);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new NodeEvidenceBundle(request.Question!, request.Evidence!),
            LocalExecutionJson.Default.NodeEvidenceBundle);
        var path = Path.Combine(directory, "observation.json");
        await using (var file = Create(path))
        {
            await file.WriteAsync(bytes, ct);
            file.Flush(flushToDisk: true);
        }
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
        ExecutionDirectory.Flush(directory);
        ExecutionDirectory.Flush(config.StateDirectory);
        return directory;
    }

    internal static async Task CopyAsync(string source, string destination, string expectedHash, long maximum, CancellationToken ct)
    {
        await using var input = File.OpenRead(source);
        if (input.Length is <= 0 || input.Length > maximum) throw new IOException("Installed artifact is not bounded.");
        await using (var output = Create(destination))
        {
            var buffer = new byte[65536];
            long copied = 0;
            int count;
            while ((count = await input.ReadAsync(buffer, ct)) != 0)
            {
                copied += count;
                if (copied > maximum) throw new IOException("Installed artifact exceeds its bound.");
                await output.WriteAsync(buffer.AsMemory(0, count), ct);
            }
            output.Flush(flushToDisk: true);
            output.Position = 0;
            if (!string.Equals(Convert.ToHexStringLower(await SHA256.HashDataAsync(output, ct)), expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Staged artifact differs from its admitted digest.");
        }
        File.SetUnixFileMode(destination, UnixFileMode.UserRead | UnixFileMode.UserExecute | UnixFileMode.GroupRead
            | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
    }

    internal static FileStream Create(string path) => new(path, new FileStreamOptions
    {
        Mode = FileMode.CreateNew, Access = FileAccess.ReadWrite, Share = FileShare.None,
        UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite
    });
}
