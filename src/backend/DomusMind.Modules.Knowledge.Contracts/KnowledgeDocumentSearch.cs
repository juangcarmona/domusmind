namespace DomusMind.Modules.Knowledge.Contracts;

/// <summary>Internal retrieval for an audience and exact revisions already authorized by Documents.</summary>
public interface IKnowledgeDocumentSearch
{
    Task<SearchResult> SearchAsync(IReadOnlyCollection<PermittedVersion> approved, string query,
        bool textOnly, int limit, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<PermittedVersion, NativeDocumentIndexStatus>> GetReadinessAsync(
        IReadOnlyCollection<PermittedVersion> approved, CancellationToken cancellationToken);
}

public enum NativeDocumentReadiness { Pending, Reading, Ready, Partial, NoExtractableText, Unreadable, TooLarge, Failed, Unavailable }

public sealed record NativeDocumentIndexStatus(
    NativeDocumentReadiness Readiness, IReadOnlyList<int>? MissingPages = null, bool Retryable = false);
