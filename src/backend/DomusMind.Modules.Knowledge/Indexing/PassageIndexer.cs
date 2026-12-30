using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Removal;
using Microsoft.EntityFrameworkCore;
using Pgvector;

namespace DomusMind.Modules.Knowledge.Indexing;

/// <summary>
/// Replaces the passages of a source with those of its new version in the transaction that records the version
/// (ADR-0021 decision 2). Embeddings are computed first: if the model cannot answer nothing is written. A source that is
/// withdrawn or retired is never indexed again, and nothing is indexed while the removal gate is closed.
/// </summary>
internal sealed class PassageIndexer(KnowledgeDbContext db, PassageEmbedder embedder, TimeProvider clock, IKnowledgeReadGate gate)
{
    public async Task IndexAsync(string owningModule, string sourceId, string version, IReadOnlyList<PassageDraft> passages, CancellationToken cancellationToken, int[]? missingPages = null)
    {
        // A removal recorded a moment ago must already be applied: a retired identity is refused even before its first publication.
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        if (!await IndexProfileFence.IsCompatibleAsync(db, embedder.Profile, cancellationToken))
            throw new EmbeddingProfileMismatchException();
        var vectors = await embedder.EmbedAsync(passages.Select(p => p.Text).ToList(), cancellationToken)
            ?? throw new EmbeddingUnavailableException("The embedding model did not answer; no passage was written.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var profile = await IndexProfileFence.LockAsync(db, exclusive: true, cancellationToken);
            if (!await IndexProfileFence.CanUseAsync(db, profile.Profile, embedder.Profile, cancellationToken))
                throw new EmbeddingProfileMismatchException();
            if (profile.Profile is null)
                await IndexProfileFence.SetAsync(db, embedder.Profile, cancellationToken);

            // The row is locked for the transaction, so a removal applied by the reconciler either commits before this read (and refuses the
            // write) or waits until the passages are committed (and then deletes them). No passage outlives its source's removal.
            var source = await db.Sources
                .FromSqlInterpolated($"SELECT * FROM knowledge.sources WHERE owning_module = {owningModule} AND source_id = {sourceId} FOR UPDATE")
                .SingleOrDefaultAsync(cancellationToken);
            if (source is null)
            {
                source = new KnowledgeSource
                {
                    Id = KnowledgeSourceId.New(), OwningModule = owningModule, SourceId = sourceId,
                    CurrentVersion = version, State = KnowledgeSourceStates.Published, UpdatedAt = clock.GetUtcNow(),
                };
                db.Sources.Add(source);
            }
            else if (source.State != KnowledgeSourceStates.Published)
            {
                throw new SourceNotPublishableException(source.State);
            }
            else
            {
                source.CurrentVersion = version;
                source.UpdatedAt = clock.GetUtcNow();
                await db.Passages.Where(p => p.SourceRef == source.Id).ExecuteDeleteAsync(cancellationToken);
            }

            source.MissingPages = missingPages;
            for (var i = 0; i < passages.Count; i++)
            {
                var passage = new Passage
                {
                    Id = PassageId.New(), SourceRef = source.Id, Version = version, Ordinal = i,
                    Place = passages[i].Place, Text = passages[i].Text,
                };
                db.Passages.Add(passage);
                db.Entry(passage).Property<Vector>("Embedding").CurrentValue = new Vector(vectors[i]);
            }

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }
}

internal sealed class EmbeddingProfileMismatchException : Exception
{
    internal EmbeddingProfileMismatchException() : base("The knowledge index must be rebuilt for the configured embedding profile.") { }
}
