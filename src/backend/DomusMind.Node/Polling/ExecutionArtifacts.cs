using System.Runtime.Versioning;
using DomusMind.Node.Execution;

namespace DomusMind.Node.Polling;

/// <summary>Private bounded originals, outside both the outbox and the untrusted runtime's mounts.</summary>
[SupportedOSPlatform("linux")]
internal static class ExecutionArtifacts
{
    internal static async Task WriteAsync(string state, Guid id, bool result, byte[] bytes, CancellationToken ct)
    {
        if (id == Guid.Empty || bytes.Length > 131072) throw new IOException("Execution artifact is not bounded.");
        var root = Path.Combine(state, "execution-artifacts");
        ExecutionDirectory.EnsurePrivate(root);
        var directory = Path.Combine(root, id.ToString("N"));
        ExecutionDirectory.EnsurePrivate(directory);
        await using (var file = new FileStream(Path.Combine(directory, result ? "result.json" : "evidence.json"), new FileStreamOptions
        {
            Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None,
            UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite
        }))
        {
            await file.WriteAsync(bytes, ct);
            file.Flush(flushToDisk: true);
        }
        ExecutionDirectory.Flush(directory);
        ExecutionDirectory.Flush(root);
        ExecutionDirectory.Flush(state);
    }
}
