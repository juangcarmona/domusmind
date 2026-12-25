namespace DomusMind.Modules.Documents.Contracts;

public interface IDocumentImportReceiptReader
{
    Task<bool> IsImportReceiptCurrentAsync(Guid familyId, Guid documentId, Guid creatorId,
        IReadOnlyList<Guid> readers, bool shared, CancellationToken cancellationToken);
}
