using System.Runtime.Versioning;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Polling;

/// <summary>Profile identity is durable before intent; restart recovery never guesses that a preparation was a diagnosis.</summary>
[SupportedOSPlatform("linux")]
internal static class ExecutionProfile
{
    internal static string Read(string state, Guid id)
    {
        var file = Path.Combine(state, "execution-profiles", id.ToString("N"));
        if (!File.Exists(file)) return NodeExecutionProtocol.Profile; // Existing diagnosis journals predate profile metadata.
        if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0 || new FileInfo(file).Length > 64)
            throw new IOException("Execution profile requires reconciliation.");
        var profile = File.ReadAllText(file);
        return profile is NodeExecutionProtocol.Profile or RepositoryPreparationProtocol.Profile or RepositoryApplicationProtocol.Profile ? profile
            : throw new IOException("Unknown execution profile.");
    }

    internal static void Record(string state, Guid id, string profile)
    {
        if (id == Guid.Empty || profile is not (NodeExecutionProtocol.Profile or RepositoryPreparationProtocol.Profile or RepositoryApplicationProtocol.Profile))
            throw new IOException("Invalid execution profile.");
        var directory = Path.Combine(state, "execution-profiles");
        ExecutionDirectory.EnsurePrivate(directory);
        var file = Path.Combine(directory, id.ToString("N"));
        if (File.Exists(file))
        {
            if (Read(state, id) != profile) throw new IOException("Execution profile differs.");
            return;
        }
        using (var stream = new FileStream(file, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write,
            Share = FileShare.None, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite }))
        {
            stream.Write(System.Text.Encoding.ASCII.GetBytes(profile)); stream.Flush(flushToDisk: true);
        }
        ExecutionDirectory.Flush(directory);
    }
}
