using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Indexing;
using DomusMind.Modules.Knowledge.Removal;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.Extraction;

// Enrollment is durable in Documents. Discover committed admissions again after restart and rebuild.
internal sealed class KnowledgeIndexDiscovery(KnowledgeDbContext db, IKnowledgeReadGate gate,
    IEnumerable<IIndexableVersionSource> sources, IKnowledgeIndexWork queue, PassageEmbedder embedder)
{
    internal async Task EnqueueAsync(CancellationToken ct)
    {
        if (!await gate.IsOpenAsync(ct) || !await IndexProfileFence.IsCompatibleAsync(db, embedder.Profile, ct)) return;

        var generation = await db.Reconciliation.AsNoTracking().Select(r => r.IndexGeneration).SingleAsync(ct);
        var indexed = (await db.Sources.AsNoTracking().Select(source => new
            {
                source.OwningModule, source.SourceId, source.CurrentVersion, source.State, HasCoverage = source.MissingPages != null,
            }).ToListAsync(ct))
            .ToDictionary(source => (source.OwningModule, source.SourceId));

        foreach (var source in sources)
        {
            foreach (var version in await source.IndexableVersionsAsync(ct))
            {
                if (indexed.TryGetValue((version.OwningModule, version.SourceId), out var previous) &&
                    (previous.State != KnowledgeSourceStates.Published || previous.CurrentVersion == version.Version && previous.HasCoverage))
                    continue;

                await queue.EnqueueAsync(new KnowledgeIndexTarget(version.OwningModule, version.SourceId,
                    version.Version, generation), ct);
            }
        }
    }
}
