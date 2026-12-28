using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Knowledge.Removal;

/// <summary>
/// The rebuild command. It deletes every passage and every source row, then applies the whole removal ledger again, so only a source
/// the ledger does not name can be indexed afterwards (ADR-0027 decision 4: after an index rebuild). Memory derived from a removed
/// source is purged by the same pass. The rebuild is an operator command: it must run while the API is stopped, because a running process
/// could index a source between the delete and the full pass. A fresh generation lets discovery queue current versions again.
/// </summary>
internal sealed class KnowledgeRebuild(KnowledgeDbContext db, RemovalReconciler reconciler, ReconciliationStatus status, IOptions<KnowledgeOptions> options)
{
    /// <summary>Returns false when the ledger could not be read; the passages are then already gone and reads stay closed.</summary>
    public async Task<bool> RebuildAsync(CancellationToken cancellationToken)
    {
        // From here on the stored bookkeeping is not trusted: the next pass, in this process or after a restart, applies the whole ledger.
        status.FullPassDone = false;
        var generation = Guid.NewGuid();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await IndexProfileFence.SetAsync(db, options.Value.EmbeddingProfile, cancellationToken);
        await db.Reconciliation.ExecuteUpdateAsync(
            s => s.SetProperty(r => r.Status, ReconciliationState.Pending)
                .SetProperty(r => r.LastAppliedSequence, 0L)
                .SetProperty(r => r.IndexGeneration, generation), cancellationToken);
        await db.Passages.ExecuteDeleteAsync(cancellationToken);
        await db.Sources.ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await reconciler.ReconcileAsync(full: true, cancellationToken);
    }
}
