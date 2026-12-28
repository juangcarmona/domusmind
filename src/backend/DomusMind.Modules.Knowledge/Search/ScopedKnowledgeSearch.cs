using DomusMind.Modules.Knowledge.Contracts;

namespace DomusMind.Modules.Knowledge.Search;

/// <summary>The <see cref="IKnowledgeSearch"/> other modules call: it resolves the caller's scope and searches inside it.</summary>
internal sealed class ScopedKnowledgeSearch(ScopeResolver resolver, KnowledgeSearch search) : IKnowledgeSearch
{
    public async Task<SearchResult> SearchAsync(KnowledgeCaller caller, string query, int limit, CancellationToken cancellationToken) =>
        await search.SearchAsync(await resolver.ResolveAsync(caller, cancellationToken), query, limit, cancellationToken);
}
