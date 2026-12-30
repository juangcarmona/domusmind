using DomusMind.Modules.Knowledge.RememberedFacts;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Removals.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DomusMind.Modules.Knowledge.Removal;

/// <summary>
/// Applies the core removal ledger to this module (ADR-0027 decisions 4 to 6). Every source a record names is blocked
/// (<c>withdrawn</c>, or <c>retired</c> when the identity can never come back), its passages are deleted and the memory derived from
/// it is purged. A source that was never published is recorded as blocked too, so the indexer refuses it later. A record names a
/// source and grants nothing. The ledger source kind is the name of the owning module.
/// </summary>
internal sealed partial class RemovalReconciler(
    KnowledgeDbContext db, IRemovalLedger ledger, ReconciliationStatus status, TimeProvider clock, ILogger<RemovalReconciler> logger)
{
    /// <summary>
    /// Reads the ledger and applies it: all of it for a full pass (start, restore, rebuild; also the first pass of a process) or only the
    /// records after the last applied sequence. Returns true when the module is up to date and reads may open.
    /// </summary>
    public async Task<bool> ReconcileAsync(bool full, CancellationToken cancellationToken)
    {
        await status.Lock.WaitAsync(cancellationToken);
        try
        {
            full |= !status.FullPassDone;
            var state = await db.Reconciliation.SingleOrDefaultAsync(s => s.Id == ReconciliationState.SingleRowId, cancellationToken);
            if (state is null)
            {
                state = new ReconciliationState();
                db.Reconciliation.Add(state);
            }

            var records = await ReadLedgerAsync(full, state.LastAppliedSequence, cancellationToken);
            if (records is null) return false;
            if (!full && records.Count == 0 && db.Entry(state).State != EntityState.Added) return true;

            await ApplyAsync(records, state, full, cancellationToken);
            if (full) status.FullPassDone = true;
            return true;
        }
        finally
        {
            status.Lock.Release();
        }
    }

    private async Task<IReadOnlyList<RemovalRecord>?> ReadLedgerAsync(bool full, long after, CancellationToken cancellationToken)
    {
        try
        {
            var records = full ? await ledger.ReadAllAsync(cancellationToken) : await ledger.ReadSinceAsync(after, cancellationToken);
            if (status.LedgerUnreadable)
            {
                status.LedgerUnreadable = false;
                LogLedgerReadable(logger);
            }

            return records;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            if (!status.LedgerUnreadable)
            {
                status.LedgerUnreadable = true;
                LogLedgerUnreadable(logger, exception);
            }

            return null;
        }
    }

    private async Task ApplyAsync(IReadOnlyList<RemovalRecord> records, ReconciliationState state, bool full, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var now = clock.GetUtcNow();
            foreach (var record in records)
                await ApplyAsync(record, now, cancellationToken);

            state.LastAppliedSequence = records.Count > 0 ? records.Max(r => r.Sequence) : full ? 0 : state.LastAppliedSequence;
            state.Status = ReconciliationState.Applied;
            state.AppliedAt = now;
            if (full) await RecordIdentityAsync(state, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task ApplyAsync(RemovalRecord record, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // A member-scoped record (restricted, revoked or lifted for one member) closes nothing for anybody else. The owning module
        // enforces it when it answers which versions a caller may read, so it never blocks the source here (ADR-0027 amendment 1).
        if (record.MemberId is not null) return;

        if (record.SourceKind == RememberedHomeReference.RemovalKind)
        {
            if (Guid.TryParse(record.SourceId, out var fact))
                await db.Set<RememberedHomeReference>().Where(entry => entry.Id == fact).ExecuteDeleteAsync(cancellationToken);
            return;
        }

        if (record.SourceKind == RememberedFact.RemovalKind)
        {
            if (Guid.TryParse(record.SourceId, out var factId))
                await db.Set<RememberedFact>().Where(fact => fact.Id == factId).ExecuteDeleteAsync(cancellationToken);
            return;
        }

        if (record.SourceKind == MemoryRemoval.SourceKind)
        {
            // A withdrawn memory entry: purge it if an older backup brought it back. Handoffs that list it report it as missing.
            if (Guid.TryParse(record.SourceId, out var entry))
            {
                var id = new MemoryEntryId(entry);
                await db.MemoryEntries.Where(e => e.Id == id).ExecuteDeleteAsync(cancellationToken);
            }

            return;
        }

        var blocked = record.Retired ? KnowledgeSourceStates.Retired : KnowledgeSourceStates.Withdrawn;
        var source = await db.Sources.SingleOrDefaultAsync(s => s.OwningModule == record.SourceKind && s.SourceId == record.SourceId, cancellationToken);
        if (source is null)
        {
            db.Sources.Add(new KnowledgeSource
            {
                Id = KnowledgeSourceId.New(), OwningModule = record.SourceKind, SourceId = record.SourceId,
                CurrentVersion = string.Empty, State = blocked, UpdatedAt = now,
            });
        }
        else
        {
            if (source.State != KnowledgeSourceStates.Retired && source.State != blocked)
            {
                source.State = blocked;
                source.UpdatedAt = now;
            }

            await db.SaveChangesAsync(cancellationToken);
            await db.Passages.Where(p => p.SourceRef == source.Id).ExecuteDeleteAsync(cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await db.MemoryEntries.Where(e => e.SourceModule == record.SourceKind && e.SourceRecordId == record.SourceId).ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>Remembers which database this state belongs to. A different one means the schema was restored or moved.</summary>
    private async Task RecordIdentityAsync(ReconciliationState state, CancellationToken cancellationToken)
    {
        var identity = await db.Database
            .SqlQuery<string>($"SELECT oid::text AS \"Value\" FROM pg_database WHERE datname = current_database()")
            .SingleAsync(cancellationToken);
        if (state.DatabaseIdentity is not null && state.DatabaseIdentity != identity) LogRestoreDetected(logger);
        state.DatabaseIdentity = identity;
    }

    [LoggerMessage(EventId = 4803, Level = LogLevel.Critical,
        Message = "The removal ledger cannot be read. Knowledge reads stay closed until it can be read and its latest record applied. Operator action: check the removals database.")]
    private static partial void LogLedgerUnreadable(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 4804, Level = LogLevel.Information, Message = "The removal ledger can be read again; applying its records before reads open.")]
    private static partial void LogLedgerReadable(ILogger logger);

    [LoggerMessage(EventId = 4805, Level = LogLevel.Warning,
        Message = "The knowledge database is not the one this reconciliation state was recorded for; it was restored or moved. The whole removal ledger is applied again.")]
    private static partial void LogRestoreDetected(ILogger logger);
}
