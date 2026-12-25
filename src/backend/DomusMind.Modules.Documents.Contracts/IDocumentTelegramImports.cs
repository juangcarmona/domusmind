namespace DomusMind.Modules.Documents.Contracts;

/// <summary>The group sharing a Telegram import asks Documents to record with the stored PDF.</summary>
public sealed record DocumentTelegramShare(Guid PairingId, long PairingGeneration,
    IReadOnlyCollection<Guid> ReaderMemberIds, bool AllowGroupSearch);

public sealed record DocumentTelegramPdf(Guid FamilyId, Guid UserId, Guid RequestId, string Title,
    string Provenance, Stream Content, long Length, bool FamilyDocument);

/// <summary>Stores PDFs that Telegram imports hand to Documents, inside the document write transaction.</summary>
public interface IDocumentTelegramImports
{
    /// <summary>The document already created for this member and creation request, if its transaction committed.</summary>
    Task<Guid?> FindCreatedAsync(Guid familyId, Guid ownerMemberId, Guid requestId, CancellationToken cancellationToken);

    /// <summary>
    /// Stores the PDF. The confirmation runs inside the document write transaction, after the document is built (its identifier is passed) and
    /// before it commits; it returns the Telegram sharing to record, or null for no sharing, and may throw to refuse.
    /// </summary>
    Task<Guid> RegisterPdfAsync(DocumentTelegramPdf pdf,
        Func<Guid, CancellationToken, Task<DocumentTelegramShare?>> confirm, CancellationToken cancellationToken);
}

/// <summary>Enrolls a member's own Telegram-shared document in the content index.</summary>
public interface IDocumentTelegramIndexing
{
    /// <summary>Returns the resulting index state.</summary>
    Task<string> EnrollAsync(Guid familyId, Guid userId, Guid documentId, Guid pairingId, long pairingGeneration,
        Guid fileRevisionId, CancellationToken cancellationToken);
}
