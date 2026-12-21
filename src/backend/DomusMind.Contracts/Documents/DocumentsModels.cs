namespace DomusMind.Contracts.Documents;

public sealed record DocumentModel(Guid Id, string Title, string Provenance, string Kind, string State,
    DateTime UpdatedAtUtc, long Version, int? Revision, long? Bytes, string? ExternalUrl,
    bool CanManage, IReadOnlyList<Guid> ReaderIds);

public sealed record DocumentStatusModel(bool Available, bool PdfAvailable);

public sealed record DocumentListModel(IReadOnlyList<DocumentModel> Documents);

public sealed record RegisterDocumentReferenceRequest(Guid RequestId, string Title, string Provenance, string Url);

public sealed record SetDocumentReadersRequest(long ExpectedVersion, IReadOnlyList<Guid> MemberIds);
