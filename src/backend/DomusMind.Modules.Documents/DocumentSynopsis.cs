using DomusMind.Domain.Documents;
using DomusMind.Contracts.Documents;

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

internal static class DocumentSynopsisMapping
{
    internal static DocumentSynopsisModel Map(DocumentSynopsis row) =>
        new(row.State, row.Text, row.Source, row.FileRevision, row.Version, row.GeneratedAtUtc);
}
