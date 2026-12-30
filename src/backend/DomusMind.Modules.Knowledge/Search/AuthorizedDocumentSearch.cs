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

    public async Task<IReadOnlyDictionary<PermittedVersion, NativeDocumentReadiness>> GetReadinessAsync(
        IReadOnlyCollection<PermittedVersion> approved, CancellationToken cancellationToken)
    {
        var scope = ScopeResolver.ResolveDocuments(approved);
        if (!await gate.IsOpenAsync(cancellationToken))
            return scope.Versions.ToDictionary(version => version, _ => NativeDocumentReadiness.Unavailable);

        var ids = scope.Versions.Select(version => version.SourceId).ToArray();
        var indexed = await db.Sources.AsNoTracking().Where(source => source.OwningModule == "documents"
            && source.State == KnowledgeSourceStates.Published && ids.Contains(source.SourceId))
            .Select(source => new
            {
                Version = new PermittedVersion(source.OwningModule, source.SourceId, source.CurrentVersion),
                HasText = db.Passages.Any(passage => passage.SourceRef == source.Id && passage.Version == source.CurrentVersion),
            })
            .ToDictionaryAsync(row => row.Version, row => row.HasText, cancellationToken);

        return scope.Versions.ToDictionary(version => version, version =>
            !indexed.TryGetValue(version, out var hasText) ? NativeDocumentReadiness.Pending
                : hasText ? NativeDocumentReadiness.Ready : NativeDocumentReadiness.NoExtractableText);
    }
}
