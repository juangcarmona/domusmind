using DomusMind.Modules.Knowledge.Infrastructure;

namespace DomusMind.Modules.Knowledge.Indexing;

internal sealed class PassageIndexer(KnowledgeDbContext db, PassageEmbedder embedder, TimeProvider clock)
{
    public Task IndexAsync(string owningModule, string sourceId, string version, IReadOnlyList<PassageDraft> passages, CancellationToken cancellationToken)
    {
        GC.KeepAlive((db, embedder, clock, owningModule, sourceId, version, passages));
        throw new NotImplementedException();
    }
}
