using DomusMind.Modules.Documents.Persistence;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

// A bounded worker shares the existing indexing machinery; it never borrows a human identity.
internal sealed class DocumentKnowledgeWork(DocumentsDbContext db, IDocumentStorage storage,
    ManageDocumentContentIndex indexing, TimeProvider time) : IDocumentFamilyIndexEnroller
{
    async Task<string> IDocumentFamilyIndexEnroller.EnrollAsync(Guid familyId, Guid documentId,
        Guid fileRevisionId, CancellationToken ct) =>
        (await EnrollAsync(familyId, new DocumentId(documentId), fileRevisionId, ct)).State;

    public Task<DocumentContentIndexModel> EnrollAsync(Guid familyId, DocumentId id,
        Guid fileId, CancellationToken ct) => indexing.EnrollFamilyAsync(familyId, id, fileId, ct);

    public async Task ProcessAsync(CancellationToken ct)
    {
        if (!storage.IsEnabled || !storage.IsAvailable) return;
        await DeleteAsync(ct);
        var now = time.GetUtcNow().UtcDateTime;
        var due = await db.Set<DocumentIndexWork>().AsNoTracking()
            .Where(item => item.NextAttemptAtUtc <= now && (item.State == "queued" || item.State == "pending" || item.State == "unavailable"
                || item.State == "telegram-queued" || item.State == "telegram-pending" || item.State == "telegram-unavailable"))
            .OrderBy(item => item.NextAttemptAtUtc).ThenBy(item => item.DocumentId).Take(3).ToListAsync(ct);
        foreach (var item in due)
        {
            var id = item.DocumentId;
            if (storage.DeletedDocuments(item.FamilyId).Contains(id.Value)) continue;
            // Commit scheduling before network work so repeated failures cannot starve the next household file.
            if (await db.Set<DocumentIndexWork>().Where(x => x.DocumentId == id && x.FileId == item.FileId
                    && x.NextAttemptAtUtc == item.NextAttemptAtUtc)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.NextAttemptAtUtc, now.AddSeconds(15)), ct) != 1) continue;
            var state = "unavailable";
            string? error = null;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
            try
            {
                // Admitted operations are observed fairly by DocumentIndexObserver. This queue owns
                // missing/uncertain admission and retries after a confirmed terminal operation failure.
                var admitted = await db.Set<DocumentContentIndex>().AsNoTracking().AnyAsync(index =>
                    index.DocumentId == id && index.FileId == item.FileId && index.State == "pending" && index.OperationId != null, ct);
                if (admitted) state = "pending";
                else
                {
                    var result = await indexing.EnrollFamilyAsync(item.FamilyId, id, item.FileId, timeout.Token);
                    state = result.State == "failed" && result.Retryable ? "unavailable" : result.State;
                }
            }
            catch (DocumentException failure)
            {
                error = failure.Code;
                state = failure.Code switch
                {
                    "document_index_no_text" => "no_text",
                    "document_index_text_too_large" => "too_large",
                    "document_not_found" => "cancelled",
                    "document_revision_changed" => "cancelled",
                    "document_index_disabled" => "cancelled",
                    _ => "unavailable",
                };
            }
            catch (Exception failure) when (DocumentContentSearch.IsUnavailable(failure, ct)) { }
            var telegramConsent = item.State.StartsWith("telegram-", StringComparison.Ordinal);
            await db.Set<DocumentIndexWork>().Where(x => x.DocumentId == id && x.FileId == item.FileId)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, telegramConsent ? $"telegram-{state}" : state)
                    .SetProperty(x => x.ErrorCode, error), ct);
        }
    }

    private async Task DeleteAsync(CancellationToken ct)
    {
        foreach (var deletion in storage.Deletions().OrderBy(item => item.LastAttemptAtUtc).Take(3))
        {
            ct.ThrowIfCancellationRequested();
            storage.RecordDeletion(deletion with { LastAttemptAtUtc = time.GetUtcNow().UtcDateTime });
            var id = new DocumentId(deletion.DocumentId);
            await db.Set<DocumentSynopsis>().Where(s => s.DocumentId == id && s.FamilyId == deletion.FamilyId).ExecuteDeleteAsync(ct);
            var family = new FamilyId(deletion.FamilyId);
            var document = await db.Set<HouseholdDocument>().SingleOrDefaultAsync(x => x.Id == id && x.FamilyId == family, ct);
            // Reconcile an older database before any index work. Reads independently consult the same ledger.
            if (document is not null)
            {
                document.Delete(deletion.DeletedAtUtc);
                await db.SaveChangesAsync(ct);
            }
            try
            {
                foreach (var fileId in deletion.FileIds) storage.PurgePdf(deletion.FamilyId, fileId);
            }
            catch (Exception failure) when (failure is DocumentException or IOException or UnauthorizedAccessException)
            { /* Original cleanup retries independently; it must not prevent permanent index retirement. */ }
            try
            {
                await indexing.RetireDeletedEvidenceAsync(deletion, ct);
                storage.RecordDeletion(deletion with
                    { LastAttemptAtUtc = time.GetUtcNow().UtcDateTime, WithdrawalCompleted = true });
            }
            catch (Exception failure) when (failure is DocumentException || DocumentContentSearch.IsUnavailable(failure, ct)) { }
            await db.Set<DocumentIndexWork>().Where(x => x.DocumentId == id)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, "cancelled"), ct);
        }
    }
}
