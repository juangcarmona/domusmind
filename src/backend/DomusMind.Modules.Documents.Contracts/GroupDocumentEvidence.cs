namespace DomusMind.Modules.Documents.Contracts;

public sealed record GroupDocumentEvidence(Guid DocumentId, string SourceRevision, int FileRevision);
