using DomusMind.Domain.Documents;

namespace DomusMind.Application.Features.Documents;

// Derived metadata has its own lifecycle; it is never an indexed source passage.
public sealed class DocumentSynopsis
{
    public Guid FileId { get; set; }
    public DocumentId DocumentId { get; set; }
    public Guid FamilyId { get; set; }
    public int FileRevision { get; set; }
    public string State { get; set; } = "pending";
    public string Source { get; set; } = "automatic";
    public string? Text { get; set; }
    public string? Profile { get; set; }
    public DateTime? GeneratedAtUtc { get; set; }
    public long Version { get; set; } = 1;
    public int Attempts { get; set; }
    public DateTime NextAttemptAtUtc { get; set; }
}

public sealed record DocumentSynopsisInput(string? Text, IReadOnlyList<string> PngPages);
public sealed record GeneratedDocumentSynopsis(string Status, string? Text, string Profile);

public interface IDocumentSynopsisInput
{
    Task<DocumentSynopsisInput> ReadAsync(Stream pdf, CancellationToken ct);
}

public interface IDocumentSynopsisGenerator
{
    Task<GeneratedDocumentSynopsis?> GenerateAsync(Guid familyId, Guid documentId, Guid fileId,
        DocumentSynopsisInput input, CancellationToken ct);
}
