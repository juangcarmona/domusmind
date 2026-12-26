using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Documents.Persistence;
using DomusMind.Modules.Removals.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DomusMind.Modules.Documents;

/// <summary>
/// Applies the core removal ledger to the Documents module (ADR-0027 decisions 4 and 6). Every document the ledger names is
/// closed to reads at once. A document that an older restored database or volume brought back is deleted again and its deletion
/// marker is written to the private volume, so the existing withdrawal removes its originals, extracted evidence and index entry.
/// </summary>
internal sealed partial class DocumentRemovalReconciler(DocumentsDbContext db, IDocumentStorage storage, IRemovalLedger ledger,
    DocumentRemovalState state, ILogger<DocumentRemovalReconciler> logger)
{
    /// <summary>
    /// Reads the whole ledger on a full pass (start, restore) or only the records after the last applied one. Returns true when
    /// the module is up to date and reads may open; false when the ledger or the private volume cannot be used.
    /// </summary>
    public async Task<bool> ReconcileAsync(bool full, CancellationToken ct)
    {
        await state.Lock.WaitAsync(ct);
        try
        {
            full |= !state.FullPassDone;
            IReadOnlyList<RemovalRecord> records;
            try
            {
                records = full ? await ledger.ReadAllAsync(ct) : await ledger.ReadSinceAsync(state.LastSequence, ct);
            }
            catch (Exception failure) when (failure is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                if (state.IsOpen) LogLedgerUnreadable(logger, failure);
                state.Close();
                return false;
            }

            var named = records.Where(record => record.SourceKind == DocumentRemovalState.SourceKind
                && Guid.TryParse(record.SourceId, out _)).ToArray();
            try
            {
                // Closed first, in memory, so a removal is effective before the slower cleanup below.
                state.Apply(named.Select(record => Guid.Parse(record.SourceId)));
                foreach (var record in named) await ApplyAsync(record, ct);
            }
            catch (Exception failure) when (failure is DocumentException or IOException or UnauthorizedAccessException)
            {
                state.Close();
                LogCannotApply(logger, failure);
                return false;
            }

            if (records.Count > 0) state.LastSequence = records.Max(record => record.Sequence);
            if (full) state.FullPassDone = true;
            state.Open();
            return true;
        }
        finally
        {
            state.Lock.Release();
        }
    }

    private async Task ApplyAsync(RemovalRecord record, CancellationToken ct)
    {
        var id = new DocumentId(Guid.Parse(record.SourceId));
        var document = await db.Set<HouseholdDocument>().SingleOrDefaultAsync(x => x.Id == id, ct);
        // A document this database does not know cannot be served; its identity stays closed through the state alone.
        if (document is null) return;
        var family = document.FamilyId.Value;
        if (storage.IsEnabled)
        {
            var retained = storage.Deletions().Any(item => item.FamilyId == family && item.DocumentId == id.Value);
            if (!retained)
            {
                var index = await db.Set<DocumentContentIndex>().AsNoTracking().SingleOrDefaultAsync(x => x.DocumentId == id, ct);
                storage.RecordDeletion(DocumentDeletions.Describe(document, index, record.RemovedAt.UtcDateTime));
            }
        }

        if (document.DeletedAtUtc is not null) return;
        document.Delete(record.RemovedAt.UtcDateTime);
        await db.Set<DocumentSynopsis>().Where(s => s.DocumentId == id && s.FamilyId == family).ExecuteDeleteAsync(ct);
        await db.SaveChangesAsync(ct);
        document.ClearDomainEvents();
        LogReopenedDocumentRemoved(logger);
    }

    [LoggerMessage(EventId = 4901, Level = LogLevel.Critical,
        Message = "The removal ledger cannot be read. Document reads stay closed until it can be read and its latest record applied. Operator action: check the removals database.")]
    private static partial void LogLedgerUnreadable(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 4902, Level = LogLevel.Critical,
        Message = "A removal record could not be applied to the documents. Document reads stay closed. Operator action: check the private document volume and the documents database.")]
    private static partial void LogCannotApply(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 4903, Level = LogLevel.Warning,
        Message = "A document that the removal ledger names was present in the restored data; it was deleted again.")]
    private static partial void LogReopenedDocumentRemoved(ILogger logger);
}
