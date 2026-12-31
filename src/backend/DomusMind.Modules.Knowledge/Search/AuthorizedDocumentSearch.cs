using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Removal;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.Search;

internal sealed class AuthorizedDocumentSearch(KnowledgeSearch search, KnowledgeDbContext db, IKnowledgeReadGate gate, IKnowledgeIndexWork jobs)
    : IKnowledgeDocumentSearch
{
    public Task<SearchResult> SearchAsync(IReadOnlyCollection<PermittedVersion> approved, string query,
        bool textOnly, int limit, CancellationToken cancellationToken) =>
        search.SearchAsync(ScopeResolver.ResolveDocuments(approved), query, limit, cancellationToken, textOnly);

    public async Task<IReadOnlyDictionary<PermittedVersion, NativeDocumentIndexStatus>> GetReadinessAsync(
        IReadOnlyCollection<PermittedVersion> approved, CancellationToken cancellationToken)
    {
        var scope = ScopeResolver.ResolveDocuments(approved);
        if (!await gate.IsOpenAsync(cancellationToken))
            return scope.Versions.ToDictionary(version => version, _ => new NativeDocumentIndexStatus(NativeDocumentReadiness.Unavailable));

        var ids = scope.Versions.Select(version => version.SourceId).ToArray();
        var indexed = await db.Sources.AsNoTracking().Where(source => source.OwningModule == "documents"
            && source.State == KnowledgeSourceStates.Published && ids.Contains(source.SourceId))
            .Select(source => new
            {
                Version = new PermittedVersion(source.OwningModule, source.SourceId, source.CurrentVersion),
                source.MissingPages,
                HasText = db.Passages.Any(passage => passage.SourceRef == source.Id && passage.Version == source.CurrentVersion),
            })
            .ToDictionaryAsync(row => row.Version, cancellationToken);

        var result = new Dictionary<PermittedVersion, NativeDocumentIndexStatus>();
        foreach (var version in scope.Versions)
        {
            if (!indexed.TryGetValue(version, out var current) || current.MissingPages is null) continue;
            result.Add(version, !current.HasText
                ? new(NativeDocumentReadiness.NoExtractableText)
                : current.MissingPages.Length == 0 ? new(NativeDocumentReadiness.Ready)
                    : new(NativeDocumentReadiness.Partial, current.MissingPages));
        }

        if (result.Count == scope.Versions.Count) return result;
        var generation = await db.Reconciliation.AsNoTracking().Select(state => state.IndexGeneration).SingleAsync(cancellationToken);
        var targets = scope.Versions.Where(version => !result.ContainsKey(version)).ToDictionary(
            version => new KnowledgeIndexTarget(version.OwningModule, version.SourceId, version.Version, generation), version => version);
        var work = await jobs.ReadProgressAsync(targets.Keys.ToArray(), cancellationToken);
        foreach (var (target, version) in targets)
            result.Add(version, StatusOf(work.GetValueOrDefault(target)));
        return result;
    }

    private static NativeDocumentIndexStatus StatusOf(KnowledgeIndexProgress? work) => work switch
    {
        { State: "claimed" } => new(NativeDocumentReadiness.Reading),
        { State: "failed", ErrorCode: "extraction_failed" } => new(NativeDocumentReadiness.Unreadable),
        { State: "failed", ErrorCode: "content_too_large" } => new(NativeDocumentReadiness.TooLarge),
        { State: "queued", ErrorCode: not null } => new(NativeDocumentReadiness.Failed, Retryable: true),
        { State: "failed" or "expired" } => new(NativeDocumentReadiness.Failed),
        { State: "cancelled" or "completed" } => new(NativeDocumentReadiness.Unavailable),
        _ => new(NativeDocumentReadiness.Pending),
    };
}
