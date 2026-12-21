using DomusMind.Domain.Documents;

namespace DomusMind.Application.Features.Documents;

public interface IDocumentTextExtractor
{
    string Profile { get; }
    ExtractedDocumentText Extract(Stream pdf, CancellationToken ct);
}

public sealed record ExtractedDocumentText(string Text, int[] LinePages);

public interface IDocumentIndexWriteLock
{
    Task<IAsyncDisposable> AcquireAsync(Guid documentId, CancellationToken ct);
}

public sealed class DocumentContentIndex
{
    public DocumentId DocumentId { get; private set; }
    public Guid FamilyId { get; private set; }
    public Guid FileId { get; private set; }
    public int FileRevision { get; private set; }
    public string Profile { get; private set; } = null!;
    public string TextDigest { get; private set; } = null!;
    public string SourceRevision { get; private set; } = null!;
    public string? ActiveSourceRevision { get; private set; }
    public Guid? OperationId { get; private set; }
    public string State { get; private set; } = null!;
    public int[] LinePages { get; private set; } = [];

    private DocumentContentIndex() { }

    internal DocumentContentIndex(DocumentId documentId, Guid familyId)
    {
        DocumentId = documentId;
        FamilyId = familyId;
    }

    internal void Enroll(Guid fileId, int fileRevision, string profile, string textDigest, int[] linePages)
    {
        FileId = fileId;
        FileRevision = fileRevision;
        Profile = profile;
        TextDigest = textDigest;
        SourceRevision = Guid.NewGuid().ToString("N");
        OperationId = null;
        State = "pending";
        LinePages = linePages;
    }

    internal void Observe(Guid operationId, string state)
    {
        OperationId = operationId;
        State = state;
        if (state == "ready") ActiveSourceRevision = SourceRevision;
    }

    internal void BeginWithdrawal() => State = "withdrawing";

    internal void FinishWithdrawal()
    {
        ActiveSourceRevision = null;
        OperationId = null;
        State = "disabled";
        LinePages = [];
    }

    internal static string SourceKey(DocumentId documentId) => $"document-{documentId.Value:D}";
}
