using DomusMind.Domain.Documents;

namespace DomusMind.Modules.Documents;

// Desired immutable revision, committed alongside the original. No request body or user credential is retained.
internal sealed class DocumentIndexWork
{
    public DocumentId DocumentId { get; set; }
    public Guid FamilyId { get; set; }
    public Guid FileId { get; set; }
    public string State { get; set; } = "queued";
    public string? ErrorCode { get; set; }
    public DateTime NextAttemptAtUtc { get; set; }
}
