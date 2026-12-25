using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Documents.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

// The steps the document write use cases share: lookup by creation request, managed lookup, queueing and commit.
internal sealed class DocumentWrites(DocumentsDbContext db, DocumentAccess access, IDocumentStorage storage,
    IEventLogWriter events)
{
    internal async Task<HouseholdDocument?> FindCreationAsync(Guid familyId, MemberId owner, Guid requestId,
        CancellationToken ct)
    {
        var document = await db.Set<HouseholdDocument>().SingleOrDefaultAsync(x => x.FamilyId == new FamilyId(familyId)
            && x.OwnerId == owner && x.CreationRequestId == requestId, ct);
        if (document is not null && (document.DeletedAtUtc is not null || storage.DeletedDocuments(familyId).Contains(document.Id.Value)))
            throw new DocumentException(410, "document_deleted");
        return document;
    }

    internal async Task<HouseholdDocument> GetManagedAsync(Guid familyId, MemberId owner, Guid documentId,
        CancellationToken ct) =>
        await access.Administrable(familyId, owner)
            .SingleOrDefaultAsync(x => x.Id == new DocumentId(documentId), ct)
        ?? throw new DocumentException(404, "document_not_found");

    internal async Task QueueIndexAsync(HouseholdDocument document, Guid fileId, CancellationToken ct)
    {
        var work = await db.Set<DocumentIndexWork>().SingleOrDefaultAsync(x => x.DocumentId == document.Id, ct);
        if (work is null) db.Set<DocumentIndexWork>().Add(new DocumentIndexWork
            { DocumentId = document.Id, FamilyId = document.FamilyId.Value, FileId = fileId });
        else { work.FileId = fileId; work.NextAttemptAtUtc = default; work.State = "queued"; work.ErrorCode = null; }
    }

    internal async Task<DocumentModel> SaveAsync(HouseholdDocument document, MemberId owner,
        IDocumentWriteTransaction tx, CancellationToken ct)
    {
        await events.WriteAsync([document], ct);
        await tx.CommitAsync(ct);
        document.ClearDomainEvents();
        return DocumentAccess.Map(document, owner, await access.IsManagerAsync(document.FamilyId.Value, owner, ct));
    }

    internal static void RequireVersion(HouseholdDocument document, long expected)
    {
        if (document.Version != expected) throw new DocumentException(409, "document_changed");
    }
}
