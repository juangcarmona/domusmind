using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;
using static DomusMind.Application.Features.Documents.DocumentWriteInputs;

namespace DomusMind.Application.Features.Documents;

public sealed class IngestDocumentPdf(IDomusMindDbContext db, DocumentAccess access, IDocumentWriteLock writeLock,
    IDocumentStorage storage, IEventLogWriter events, TimeProvider time)
{
    internal async Task<DocumentModel> RegisterAsync(RegisterPdfCommand command, CancellationToken ct,
        Func<HouseholdDocument, Guid, CancellationToken, Task>? confirmSource = null)
    {
        var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var title = RequireText(command.Title, 160);
        var provenance = RequireText(command.Provenance, 300);
        RequireRequestId(command.RequestId);
        await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
        var existing = await access.Owned(command.FamilyId, owner)
            .SingleOrDefaultAsync(x => x.CreationRequestId == command.RequestId, ct);
        await using var staged = await storage.StagePdfAsync(command.FamilyId, command.Content, command.Length, ct);
        if (existing is not null)
        {
            RequireSameCreation(existing, title, provenance, null);
            RequireSamePdf(existing.Revisions.Single(x => x.Number == 1), staged);
            return DocumentAccess.Map(existing, owner);
        }

        var now = time.GetUtcNow().UtcDateTime;
        var document = new HouseholdDocument(new FamilyId(command.FamilyId), owner, command.RequestId,
            title, provenance, null, now);
        var revisionId = Guid.NewGuid();
        document.AddPdf(revisionId, command.RequestId, staged.Length, staged.Digest, now);
        if (confirmSource is not null) await confirmSource(document, revisionId, ct);
        db.Set<HouseholdDocument>().Add(document);
        staged.Promote(revisionId);
        await events.WriteAsync([document], ct);
        await tx.CommitAsync(ct);
        document.ClearDomainEvents();
        return DocumentAccess.Map(document, owner);
    }
}
