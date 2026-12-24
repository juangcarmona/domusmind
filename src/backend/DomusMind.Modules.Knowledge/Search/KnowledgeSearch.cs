using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Indexing;
using DomusMind.Modules.Knowledge.Infrastructure;

namespace DomusMind.Modules.Knowledge.Search;

internal sealed class KnowledgeSearch(KnowledgeDbContext db, PassageEmbedder embedder)
{
    public Task<SearchResult> SearchAsync(PermittedScope scope, string query, int limit, CancellationToken cancellationToken)
    {
        GC.KeepAlive((db, embedder, scope, query, limit));
        throw new NotImplementedException();
    }
}
