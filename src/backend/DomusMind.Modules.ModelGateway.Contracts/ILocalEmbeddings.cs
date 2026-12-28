namespace DomusMind.Modules.ModelGateway.Contracts;

/// <summary>
/// Embeddings for household text (ADR-0021 decision 3, ADR-0028). Only a local endpoint ever answers; there is no fallback to a
/// hosted provider. The core calls the endpoint; callers never see its address or key.
/// </summary>
public interface ILocalEmbeddings
{
    public const string DefaultModel = "nomic-embed-text";

    /// <summary>One vector per input, in input order, or an unavailable outcome when no local endpoint could answer.</summary>
    Task<EmbeddingOutcome> EmbedAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken);
}

/// <summary>The vectors, or null when the embedding model could not answer.</summary>
public sealed record EmbeddingOutcome(IReadOnlyList<float[]>? Vectors)
{
    public bool IsAvailable => Vectors is not null;

    public static EmbeddingOutcome Unavailable { get; } = new((IReadOnlyList<float[]>?)null);
}
