namespace DomusMind.Application.Features.Documents;

public static class DocumentPilotLimits
{
    public const int PdfBytes = 10 * 1024 * 1024;
    public const int HouseholdBytes = 100 * 1024 * 1024;
    public const int RequestBytes = PdfBytes + 64 * 1024;
}

public interface IDocumentStorage
{
    bool IsEnabled { get; }
    bool IsAvailable { get; }
    Task<IStagedPdf> StagePdfAsync(Guid familyId, Stream content, long length, CancellationToken ct);
    Stream OpenPdf(Guid familyId, Guid revisionId);
    IReadOnlyList<Guid> DeletedDocuments(Guid familyId) => [];
    IReadOnlyList<DocumentDeletion> Deletions() => [];
    IReadOnlyList<DocumentAccessSnapshot> AccessSnapshots(Guid familyId) => [];
    void RecordAccessSnapshot(DocumentAccessSnapshot snapshot) => throw new DocumentException(503, "document_deletion_ledger_unavailable");
    void RecordDeletion(DocumentDeletion deletion) => throw new DocumentException(503, "document_deletion_ledger_unavailable");
    void PurgePdf(Guid familyId, Guid revisionId) => throw new DocumentException(503, "document_storage_unavailable");
}

public interface IStagedPdf : IAsyncDisposable
{
    long Length { get; }
    string Digest { get; }
    void Promote(Guid revisionId);
}

public interface IDocumentWriteLock
{
    Task<IDocumentWriteTransaction> BeginAsync(Guid familyId, CancellationToken ct);
    Task FenceActorAsync(Guid familyId, Guid userId, CancellationToken ct) => Task.CompletedTask;
}

public interface IDocumentWriteTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}

public sealed class DocumentException(int status, string code) : Exception("The document operation could not be completed.")
{
    public int Status { get; } = status;
    public string Code { get; } = code;
}

// Kept independently of the metadata database so an older restore cannot reopen deleted originals.
public sealed record DocumentDeletion(Guid FamilyId, Guid DocumentId, Guid[] FileIds, string[] SourceRevisions,
    DateTime DeletedAtUtc, DateTime? LastAttemptAtUtc = null, bool WithdrawalCompleted = false);

// A positive snapshot is applicable only to a database at least as new as its committed policy version.
public sealed record DocumentAccessSnapshot(Guid FamilyId, Guid DocumentId, long Version, long MinimumDatabaseVersion,
    bool WholeFamily, Guid[] ReaderIds, bool AllowGroupSearch);
