using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Private immutable intent and receipts. Missing evidence is never permission to repeat a file effect.</summary>
[SupportedOSPlatform("linux")]
internal static class ApplicationRecords
{
    internal static bool RefusedBeforeEffect(ExecutionJournal journal) =>
        journal.ReadReceipts().LastOrDefault() is { Stage: ExecutionStage.Refused, ProcessStopped: true };

    internal static string JournalRoot(LauncherConfiguration c) => Path.Combine(c.StateDirectory, "application-journal");
    internal static string DirectoryPath(LauncherConfiguration c, Guid id) => Path.Combine(c.StateDirectory, "applications", id.ToString("N"));
    internal static int Retained(LauncherConfiguration c)
    {
        var root = JournalRoot(c); ExecutionDirectory.EnsurePrivate(root);
        return Directory.EnumerateDirectories(root).Take(RepositoryApplicationProtocol.MaximumRetained + 1).Count();
    }

    internal static Task IntentAsync(LauncherConfiguration c, RepositoryApplicationIntent intent, CancellationToken ct)
    {
        ValidateIntent(intent, intent.ExecutionId);
        return WriteAsync(c, intent.ExecutionId, "intent.json", intent, RepositoryApplicationJson.Default.RepositoryApplicationIntent, ct);
    }

    internal static RepositoryApplicationIntent? Intent(LauncherConfiguration c, Guid id)
    {
        var value = Read(c, id, "intent.json", RepositoryApplicationJson.Default.RepositoryApplicationIntent);
        if (value is not null) ValidateIntent(value, id);
        return value;
    }

    private static void ValidateIntent(RepositoryApplicationIntent value, Guid id)
    {
        if (id == Guid.Empty || value.Version != 1 || value.ExecutionId != id || value.Generation <= 0
            || !RepositoryWorkspaceRules.Hex(value.SpecificationDigest, 64) || !RepositoryApplicationRules.Target(value.Target)
            || !RepositoryApplicationRules.Binding(value.Binding)
            || value.Binding.TargetId != value.Target.TargetId || value.Binding.TargetRevision != value.Target.Revision
            || value.Binding.RuntimeSha256 != value.Target.RuntimeSha256 || value.Binding.BeforeSha256 != value.Target.CurrentSha256)
            throw new InvalidDataException("Application intent differs.");
    }

    internal static Task ReceiptAsync(LauncherConfiguration c, RepositoryApplicationReceipt receipt, CancellationToken ct)
    {
        var intent = Intent(c, receipt.ExecutionId);
        if (intent is null || !Matches(intent, receipt)) throw new InvalidDataException("Application receipt is invalid.");
        return WriteAsync(c, receipt.ExecutionId, "receipt.json", receipt, RepositoryApplicationJson.Default.RepositoryApplicationReceipt, ct);
    }

    internal static RepositoryApplicationReceipt? Receipt(LauncherConfiguration c, Guid id)
    {
        var intent = Intent(c, id);
        if (intent is null) return null;
        var receipt = Read(c, id, "receipt.json", RepositoryApplicationJson.Default.RepositoryApplicationReceipt)
            ?? Read(c, id, "forensic.json", RepositoryApplicationJson.Default.RepositoryApplicationReceipt);
        if (receipt is not null && !Matches(intent, receipt))
            throw new InvalidDataException("Stored application receipt differs.");
        return receipt;
    }

    private static bool Matches(RepositoryApplicationIntent i, RepositoryApplicationReceipt r) => RepositoryApplicationRules.Receipt(r)
        && r.ExecutionId == i.ExecutionId && r.Generation == i.Generation && r.PreparationExecutionId == i.Binding.PreparationExecutionId
        && r.ArtifactSha256 == i.Binding.ArtifactSha256 && r.TargetId == i.Target.TargetId && r.TargetRevision == i.Target.Revision
        && r.BaseRevision == i.Target.BaseRevision && r.SourcePath == i.Target.SourcePath
        && r.BeforeSha256 == i.Binding.BeforeSha256 && r.AfterSha256 == i.Binding.AfterSha256;

    internal static async Task<RepositoryApplicationReceipt?> RecoverAsync(LauncherConfiguration c, Guid id, CancellationToken ct)
    {
        var intent = Intent(c, id);
        if (intent is null) return null;
        var receipt = Receipt(c, id);
        if (receipt is not null) return receipt;
        var current = ApplicationInstallation.Load(c);
        var same = current?.Target.TargetId == intent.Target.TargetId && current.Target.Revision == intent.Target.Revision
            && current.Target.RuntimeSha256 == intent.Target.RuntimeSha256;
        receipt = new(1, id, intent.Generation, intent.Binding.PreparationExecutionId, intent.Binding.ArtifactSha256,
            intent.Target.TargetId, intent.Target.Revision, intent.Target.BaseRevision, intent.Target.SourcePath,
            intent.Binding.BeforeSha256, intent.Binding.AfterSha256, same ? current!.Target.CurrentSha256 : null,
            same ? current!.Target.BaseRevision : null, "unknown", true, DateTimeOffset.UtcNow);
        await WriteAsync(c, id, "forensic.json", receipt, RepositoryApplicationJson.Default.RepositoryApplicationReceipt, ct);
        return receipt;
    }

    private static T? Read<T>(LauncherConfiguration c, Guid id, string name, JsonTypeInfo<T> type) where T : class
    {
        var path = Path.Combine(DirectoryPath(c, id), name);
        if (!File.Exists(path)) return null;
        if (!UnixFileOwnership.IsAdministratorFile(path, UnixPeerIdentity.CurrentUserId, executable: false))
            throw new IOException("Application record ownership differs.");
        return JsonSerializer.Deserialize(RepositoryInstallation.ReadBounded(path, 16384), type)
            ?? throw new InvalidDataException("Application record is unavailable.");
    }

    private static async Task WriteAsync<T>(LauncherConfiguration c, Guid id, string name, T value, JsonTypeInfo<T> type, CancellationToken ct)
    {
        if (id == Guid.Empty) throw new ArgumentException("Execution identity required.");
        var root = Path.Combine(c.StateDirectory, "applications"); ExecutionDirectory.EnsurePrivate(root);
        var directory = DirectoryPath(c, id); ExecutionDirectory.EnsurePrivate(directory);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, type);
        if (bytes.Length > 16384) throw new InvalidDataException("Application record exceeds its bound.");
        var path = Path.Combine(directory, name);
        if (File.Exists(path))
        {
            if (!UnixFileOwnership.IsAdministratorFile(path, UnixPeerIdentity.CurrentUserId, executable: false)
                || !RepositoryInstallation.ReadBounded(path, 16384).AsSpan().SequenceEqual(bytes))
                throw new IOException("Immutable application record differs.");
            return;
        }
        // A crash cannot accumulate new pending files on repeated recovery. An uncertain prior pending file is retained.
        var pending = Path.Combine(directory, name + ".pending");
        await using (var file = LauncherStaging.Create(pending)) { await file.WriteAsync(bytes, ct); file.Flush(flushToDisk: true); }
        File.Move(pending, path, overwrite: false); ExecutionDirectory.Flush(directory); ExecutionDirectory.Flush(root);
    }
}
