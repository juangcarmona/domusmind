using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Documents.Persistence;
using Microsoft.EntityFrameworkCore;
using static DomusMind.Modules.Documents.DocumentWriteInputs;

namespace DomusMind.Modules.Documents;

// Stores a PDF as a new document. The Telegram import port reuses it with a confirmation inside the transaction.
internal sealed class IngestDocumentPdf(DocumentsDbContext db, DocumentAccess access, IDocumentWriteLock writeLock,
    IDocumentStorage storage, IEventLogWriter events, TimeProvider time)
{
    internal async Task<DocumentModel> RegisterAsync(RegisterDocumentPdf.Command command, CancellationToken ct,
        Func<Guid, CancellationToken, Task<DocumentTelegramShare?>>? confirm = null)
    {
        var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var title = RequireText(command.Title, 160);
        var provenance = RequireText(command.Provenance, 300);
        RequireRequestId(command.RequestId);
        await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
        await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
        await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var existing = await db.Set<HouseholdDocument>().SingleOrDefaultAsync(x => x.FamilyId == new FamilyId(command.FamilyId)
            && x.OwnerId == owner && x.CreationRequestId == command.RequestId, ct);
        if (existing is not null && (existing.DeletedAtUtc is not null || storage.DeletedDocuments(command.FamilyId).Contains(existing.Id.Value)))
            throw new DocumentException(410, "document_deleted");
        await using var staged = await storage.StagePdfAsync(command.FamilyId, command.Content, command.Length, ct);
        if (existing is not null)
        {
            RequireSameCreation(existing, title, provenance, null);
            RequireSamePdf(existing.Revisions.Single(x => x.Number == 1), staged);
            return DocumentAccess.Map(existing, owner, await access.IsManagerAsync(command.FamilyId, owner, ct));
        }

        var now = time.GetUtcNow().UtcDateTime;
        var document = new HouseholdDocument(new FamilyId(command.FamilyId), owner, command.RequestId,
            title, provenance, null, now, command.FamilyDocument);
        var revisionId = Guid.NewGuid();
        document.AddPdf(revisionId, command.RequestId, staged.Length, staged.Digest, now);
        if (confirm is not null && await confirm(document.Id.Value, ct) is { } share)
            document.ShareFromTelegram(share.PairingId, share.PairingGeneration, revisionId,
                share.ReaderMemberIds.Select(id => new MemberId(id)).ToHashSet(), share.AllowGroupSearch,
                time.GetUtcNow().UtcDateTime);
        db.Set<HouseholdDocument>().Add(document);
        if (document.IsFamilyDocument) db.Set<DocumentIndexWork>().Add(new DocumentIndexWork
            { DocumentId = document.Id, FamilyId = command.FamilyId, FileId = revisionId });
        db.Set<DocumentSynopsis>().Add(new() { DocumentId = document.Id, FamilyId = command.FamilyId, FileId = revisionId, FileRevision = 1 });
        staged.Promote(revisionId);
        await events.WriteAsync([document], ct);
        await tx.CommitAsync(ct);
        document.ClearDomainEvents();
        return DocumentAccess.Map(document, owner, await access.IsManagerAsync(command.FamilyId, owner, ct))
            with { SearchState = document.IsFamilyDocument ? "pending" : null };
    }
}
