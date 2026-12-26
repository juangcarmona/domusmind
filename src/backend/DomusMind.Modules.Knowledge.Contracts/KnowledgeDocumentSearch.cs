namespace DomusMind.Modules.Knowledge.Contracts;

/// <summary>Internal retrieval for an audience and exact revisions already authorized by Documents.</summary>
public interface IKnowledgeDocumentSearch
{
    Task<SearchResult> SearchAsync(IReadOnlyCollection<PermittedVersion> approved, string query,
        bool textOnly, int limit, CancellationToken cancellationToken);

    Task<bool> IsIndexedAsync(IReadOnlyCollection<PermittedVersion> approved, CancellationToken cancellationToken);
}
