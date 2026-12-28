using DomusMind.Modules.Documents.Contracts;
using System.Text.Json;

namespace DomusMind.Modules.Documents;

internal sealed partial class PrivateDocumentVolume
{
    private string? LedgerRoot => options.Value.DeletionLedgerRoot ?? (PrivateRoot is { } root ? Path.Combine(root, ".deletions") : null);

    public IReadOnlyList<Guid> DeletedDocuments(Guid familyId) => Deletions()
        .Where(item => item.FamilyId == familyId).Select(item => item.DocumentId).ToArray();

    public IReadOnlyList<DocumentDeletion> Deletions()
    {
        if (LedgerRoot is not { } root) return [];
        if (!OperatingSystem.IsLinux()) throw LedgerUnavailable();
        try
        {
            if (!Directory.Exists(root))
            {
                if (options.Value.DeletionLedgerRoot is not null) throw LedgerUnavailable();
                return [];
            }
            if (!IsPrivateRoot(root)) throw LedgerUnavailable();
            var markers = new List<DocumentDeletion>();
            foreach (var path in Directory.EnumerateFiles(root, "*.deleted.json"))
            {
                if (new FileInfo(path).LinkTarget is not null || new FileInfo(path).Length > 65536 || File.GetUnixFileMode(path) != PrivateFile)
                    throw LedgerUnavailable();
                var item = JsonSerializer.Deserialize<DocumentDeletion>(File.ReadAllText(path)) ?? throw LedgerUnavailable();
                if (item.DocumentId == Guid.Empty || item.FamilyId == Guid.Empty || item.FileIds is null || item.SourceRevisions is null
                    || item.FileIds.Any(id => id == Guid.Empty)
                    || Path.GetFileName(path) != $"{item.FamilyId:N}-{item.DocumentId:N}.deleted.json") throw LedgerUnavailable();
                markers.Add(item);
            }
            return markers;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        { throw LedgerUnavailable(); }
    }

    public void RecordDeletion(DocumentDeletion deletion)
    {
        if (!OperatingSystem.IsLinux() || !IsAvailable || LedgerRoot is not { } root) throw LedgerUnavailable();
        string? pending = null;
        try
        {
            Directory.CreateDirectory(root, PrivateDirectory);
            if (!IsPrivateRoot(root)) throw LedgerUnavailable();
            var existing = Deletions().SingleOrDefault(item => item.DocumentId == deletion.DocumentId && item.FamilyId == deletion.FamilyId);
            if (existing is not null) deletion = deletion with
            {
                FileIds = existing.FileIds.Union(deletion.FileIds).ToArray(),
                SourceRevisions = existing.SourceRevisions.Union(deletion.SourceRevisions).ToArray(),
                DeletedAtUtc = existing.DeletedAtUtc,
            };
            pending = Path.Combine(root, $".pending-{Guid.NewGuid():N}");
            using (var stream = new FileStream(pending, new FileStreamOptions
            { Mode = FileMode.CreateNew, Access = FileAccess.Write, UnixCreateMode = PrivateFile }))
            {
                JsonSerializer.Serialize(stream, deletion);
                stream.Flush(flushToDisk: true);
            }
            File.Move(pending, Path.Combine(root, $"{deletion.FamilyId:N}-{deletion.DocumentId:N}.deleted.json"), overwrite: true);
            FlushDirectory(root);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { throw LedgerUnavailable(); }
        finally { if (pending is not null) File.Delete(pending); }
    }

    public IReadOnlyList<DocumentAccessSnapshot> AccessSnapshots(Guid familyId)
    {
        if (LedgerRoot is not { } root) return [];
        if (!OperatingSystem.IsLinux()) throw LedgerUnavailable();
        if (!Directory.Exists(root))
        {
            if (options.Value.DeletionLedgerRoot is not null) throw LedgerUnavailable();
            return [];
        }
        if (!IsPrivateRoot(root)) throw LedgerUnavailable();
        try
        {
            var snapshots = new List<DocumentAccessSnapshot>();
            foreach (var path in Directory.EnumerateFiles(root, $"{familyId:N}-*.access.json"))
            {
                var file = new FileInfo(path);
                if (file.LinkTarget is not null || file.Length > 65536 || File.GetUnixFileMode(path) != PrivateFile)
                    throw LedgerUnavailable();
                var snapshot = JsonSerializer.Deserialize<DocumentAccessSnapshot>(File.ReadAllText(path)) ?? throw LedgerUnavailable();
                if (snapshot.FamilyId != familyId || snapshot.DocumentId == Guid.Empty || snapshot.ReaderIds is null
                    || snapshot.ReaderIds.Any(id => id == Guid.Empty) || snapshot.Version < 1 || snapshot.MinimumDatabaseVersion < 0
                    || Path.GetFileName(path) != $"{familyId:N}-{snapshot.DocumentId:N}.access.json") throw LedgerUnavailable();
                snapshots.Add(snapshot);
            }
            return snapshots;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { throw LedgerUnavailable(); }
    }

    public void RecordAccessSnapshot(DocumentAccessSnapshot snapshot)
    {
        if (!OperatingSystem.IsLinux() || !IsAvailable || LedgerRoot is not { } root) throw LedgerUnavailable();
        string? pending = null;
        try
        {
            Directory.CreateDirectory(root, PrivateDirectory);
            if (!IsPrivateRoot(root)) throw LedgerUnavailable();
            pending = Path.Combine(root, $".pending-{Guid.NewGuid():N}");
            using (var stream = new FileStream(pending, new FileStreamOptions
                { Mode = FileMode.CreateNew, Access = FileAccess.Write, UnixCreateMode = PrivateFile }))
            {
                JsonSerializer.Serialize(stream, snapshot);
                stream.Flush(flushToDisk: true);
            }
            File.Move(pending, Path.Combine(root, $"{snapshot.FamilyId:N}-{snapshot.DocumentId:N}.access.json"), overwrite: true);
            FlushDirectory(root);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { throw LedgerUnavailable(); }
        finally { if (pending is not null) File.Delete(pending); }
    }

    public void PurgePdf(Guid familyId, Guid revisionId)
    {
        if (!OperatingSystem.IsLinux() || familyId == Guid.Empty || revisionId == Guid.Empty)
            throw new DocumentException(503, "document_storage_unavailable");
        lock (_location.Gate)
        {
            var directory = HouseholdPath(RequireRoot(), familyId);
            if (!Directory.Exists(directory)) return;
            if (!IsPrivateRoot(directory)) throw new DocumentException(503, "document_storage_unavailable");
            var path = PdfPath(directory, revisionId);
            if (new FileInfo(path).LinkTarget is not null) throw new DocumentException(503, "document_storage_unavailable");
            File.Delete(path);
            FlushDirectory(directory);
        }
    }

    private static DocumentException LedgerUnavailable() => new(503, "document_deletion_ledger_unavailable");
}
