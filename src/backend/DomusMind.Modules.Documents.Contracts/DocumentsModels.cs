namespace DomusMind.Modules.Documents.Contracts;

public sealed record DocumentModel(Guid Id, string Title, string Provenance, string Kind, string State,
    DateTime UpdatedAtUtc, long Version, int? Revision, long? Bytes, string? ExternalUrl,
    bool CanManage, IReadOnlyList<Guid> ReaderIds, Guid? AssetId = null, string? SearchState = null,
    string? SearchError = null, bool CanRevokeTelegramSearch = false, bool IsFamilyDocument = false, bool ShareWithWholeFamily = false, Guid? OwnerId = null, DocumentSynopsisModel? Synopsis = null);

public sealed record DocumentStatusModel(bool Available, bool PdfAvailable, bool ContentSearchConfigured = false,
    bool QuestionsConfigured = false, string? FamilyFilesPath = null, string? FamilyFilesBasePath = null,
    string? FamilyFilesFolder = null);

public sealed record SetFamilyFilesFolderRequest(string ExpectedFolder, string Folder);

public sealed record DocumentListModel(IReadOnlyList<DocumentModel> Documents);

public sealed record RegisterDocumentReferenceRequest(Guid RequestId, string Title, string Provenance, string Url, bool FamilyDocument = true);

public sealed record SetDocumentReadersRequest(long ExpectedVersion, IReadOnlyList<Guid> MemberIds, bool ShareWithWholeFamily = false);

public sealed record SetDocumentAssetRequest(long ExpectedVersion, Guid? AssetId);

public sealed record DocumentDeletionModel(bool Deleted, bool WithdrawalPending);
