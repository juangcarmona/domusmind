namespace DomusMind.Modules.Knowledge.Contracts;

/// <summary>
/// Who is asking. <see cref="UserId"/> is the authentication identity of the signed-in user (ADR-0002), not the household member
/// identifier. An <see cref="IPermittedVersionSource"/> maps it to a member in its own module before it decides what the caller may read.
/// </summary>
public sealed record KnowledgeCaller(Guid UserId);

/// <summary>One exact version of one source that the caller may read (ADR-0021 decision 4).</summary>
public sealed record PermittedVersion(string OwningModule, string SourceId, string Version);

/// <summary>
/// Implemented by a module that owns searchable sources (for example Household Documents). It answers, per request, which
/// versions the caller may read. Knowledge never decides access itself; it only intersects the answers with what is indexed.
/// </summary>
public interface IPermittedVersionSource
{
    /// <summary>The module this source speaks for. Versions that name another module are ignored.</summary>
    string OwningModule { get; }

    Task<IReadOnlyList<PermittedVersion>> PermittedVersionsAsync(KnowledgeCaller caller, CancellationToken cancellationToken);
}

/// <summary>Opens the original content of a source version so Knowledge can extract its text. Implemented by the owning module.</summary>
public interface IDocumentContentSource
{
    string OwningModule { get; }

    /// <summary>The content of the exact version, or null when it no longer exists or may not be indexed.</summary>
    Task<Stream?> OpenAsync(string sourceId, string version, CancellationToken cancellationToken);
}

/// <summary>The owning module's current search admissions, for backfill and index rebuild.</summary>
public interface IIndexableVersionSource
{
    Task<IReadOnlyList<PermittedVersion>> IndexableVersionsAsync(CancellationToken cancellationToken);
}

/// <summary>A matching passage. Every passage names its source, version and place.</summary>
public sealed record SearchPassage(string OwningModule, string SourceId, string Version, string Place, string Text, double Score,
    string? DocumentTitle = null, string? DocumentUrl = null);

public sealed record DocumentCitationTarget(string Title, string RevisionUrl);

/// <summary>Resolves metadata for exact source versions that the requester may still read.</summary>
public interface IDocumentCitationSource
{
    Task<IReadOnlyDictionary<PermittedVersion, DocumentCitationTarget>> ResolveAsync(
        KnowledgeCaller caller, IReadOnlyCollection<PermittedVersion> approved, CancellationToken cancellationToken);
}

/// <summary>
/// The answer of a search. When <see cref="MeaningAvailable"/> is false the embedding model could not answer and
/// <see cref="Passages"/> is empty: the result never falls back to text matches (ADR-0021 decision 4). When <see cref="ReadsOpen"/>
/// is false knowledge reads are closed until the removal ledger is applied, and nothing was searched.
/// </summary>
public sealed record SearchResult(bool MeaningAvailable, IReadOnlyList<SearchPassage> Passages, bool ReadsOpen = true)
{
    public static SearchResult Unavailable { get; } = new(false, []);

    /// <summary>Knowledge reads are closed because the removal ledger has not been applied or cannot be read (ADR-0027 decision 4). Nothing was searched.</summary>
    public static SearchResult Closed { get; } = new(false, [], false);

    public static SearchResult Empty { get; } = new(true, []);
}

/// <summary>Request body of the search endpoints.</summary>
public sealed record SearchKnowledgeRequest(string Query, int? Limit);

/// <summary>Scoped search for other modules. It resolves the caller's permitted scope itself and searches inside it.</summary>
public interface IKnowledgeSearch
{
    Task<SearchResult> SearchAsync(KnowledgeCaller caller, string query, int limit, CancellationToken cancellationToken);
}
