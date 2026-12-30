using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>One fixed same-mount replacement. The caller must persist intent and validate retained preparation evidence first.</summary>
[SupportedOSPlatform("linux")]
internal static class ApplicationFileReplace
{
    internal static async Task<RepositoryApplicationReceipt> RunAsync(LauncherConfiguration config, ApplicationInstallation enrolled,
        Guid executionId, long generation, RepositoryApplicationBinding binding, RepositoryPreparationArtifact artifact,
        Func<bool> mayCommit, CancellationToken ct)
    {
        var temporary = Path.Combine(enrolled.StagingDirectory, executionId.ToString("N") + ".pending");
        var commitEntered = false;
        var pendingCreated = false;
        RepositoryApplicationReceipt Receipt(string outcome, string? observed, string? head) => new(1, executionId, generation,
            binding.PreparationExecutionId, binding.ArtifactSha256, binding.TargetId, binding.TargetRevision,
            enrolled.Target.BaseRevision, enrolled.Target.SourcePath, binding.BeforeSha256, binding.AfterSha256,
            observed, head, outcome, true, DateTimeOffset.UtcNow);
        ApplicationInstallation? Current() => ApplicationInstallation.Load(config);
        bool Matches(ApplicationInstallation? current) => current is not null && current.Target.TargetId == binding.TargetId
            && current.Target.Revision == binding.TargetRevision && current.Target.RuntimeSha256 == binding.RuntimeSha256
            && current.Target.CurrentSha256 == binding.BeforeSha256 && current.Identity == enrolled.Identity;
        try
        {
            var current = Current();
            if (executionId == Guid.Empty || generation <= 0 || !RepositoryApplicationRules.Eligible(artifact)
                || artifact.ExecutionId != binding.PreparationExecutionId || RepositoryArtifact.Digest(artifact) != binding.ArtifactSha256
                || artifact.RepositoryFullName != enrolled.Target.RepositoryFullName || artifact.RepositoryId != enrolled.Target.RepositoryId
                || artifact.BaseRevision != enrolled.Target.BaseRevision || artifact.Changes[0].Path != enrolled.Target.SourcePath
                || artifact.Changes[0].BeforeSha256 != binding.BeforeSha256 || artifact.Changes[0].AfterSha256 != binding.AfterSha256
                || !Matches(current) || !mayCommit()) return Receipt("refused", current?.Target.CurrentSha256, current?.Target.BaseRevision);
            var bytes = Encoding.UTF8.GetBytes(artifact.Changes[0].After!);
            if (bytes.Length > RepositoryApplicationProtocol.MaximumFileBytes) return Receipt("refused", null, null);
            await using (var pending = LauncherStaging.Create(temporary))
            {
                pendingCreated = true;
                await pending.WriteAsync(bytes, ct);
                File.SetUnixFileMode(temporary, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
                pending.Flush(flushToDisk: true);
            }
            ExecutionDirectory.Flush(enrolled.StagingDirectory);
            current = Current();
            ct.ThrowIfCancellationRequested();
            if (!Matches(current) || !mayCommit()) return Receipt("refused", current?.Target.CurrentSha256, current?.Target.BaseRevision);
            // Beyond this point a failed syscall or receipt can be ambiguous. Never retry or compensate.
            commitEntered = true;
            File.Move(temporary, enrolled.FilePath, overwrite: true);
            ExecutionDirectory.Flush(enrolled.StagingDirectory);
            ExecutionDirectory.Flush(Path.GetDirectoryName(enrolled.FilePath)!);
            var after = Current();
            var head = ApplicationInstallation.ReadHead(enrolled.Configuration);
            var observed = after?.Target.CurrentSha256;
            return Receipt(observed == binding.AfterSha256 && head == enrolled.Target.BaseRevision ? "applied" : "unknown", observed, head);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or OperationCanceledException)
        {
            return Receipt(commitEntered ? "unknown" : "refused", null, null);
        }
        finally
        {
            if (!commitEntered && pendingCreated && File.Exists(temporary))
            {
                // The exact task-owned pending file is disposable only when commitment was never entered.
                try { File.Delete(temporary); ExecutionDirectory.Flush(enrolled.StagingDirectory); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
    }
}
