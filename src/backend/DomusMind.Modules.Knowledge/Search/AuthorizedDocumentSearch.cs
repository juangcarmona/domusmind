using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Removal;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.Search;

internal sealed class AuthorizedDocumentSearch(KnowledgeSearch search, KnowledgeDbContext db, IKnowledgeReadGate gate)
    : IKnowledgeDocumentSearch
{
    public Task<SearchResult> SearchAsync(IReadOnlyCollection<PermittedVersion> approved, string query,
        bool textOnly, int limit, CancellationToken cancellationToken) =>
        search.SearchAsync(ScopeResolver.ResolveDocuments(approved), query, limit, cancellationToken, textOnly);

    public async Task<bool> IsIndexedAsync(IReadOnlyCollection<PermittedVersion> approved, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) return false;
        var scope = ScopeResolver.ResolveDocuments(approved);
        var ids = scope.Versions.Select(version => version.SourceId).ToArray();
        var versions = await db.Sources.AsNoTracking().Where(source => source.OwningModule == "documents"
            && source.State == KnowledgeSourceStates.Published && ids.Contains(source.SourceId))
            .Select(source => new PermittedVersion(source.OwningModule, source.SourceId, source.CurrentVersion))
            .ToListAsync(cancellationToken);
        return scope.Versions.All(versions.ToHashSet().Contains);
    }
}
