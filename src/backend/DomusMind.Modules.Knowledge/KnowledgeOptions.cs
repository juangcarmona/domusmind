using System.Text.Json;
using DomusMind.Modules.ModelGateway.Contracts;

namespace DomusMind.Modules.Knowledge;

/// <summary>Configuration section "Knowledge".</summary>
internal sealed class KnowledgeOptions
{
    public const string Section = "Knowledge";
    public const int DefaultEmbeddingDimensions = 768;

    public bool NativeIndexingEnabled { get; set; }

    public int EmbeddingDimensions { get; set; } = DefaultEmbeddingDimensions;
    internal string EmbeddingModel { get; set; } = ILocalEmbeddings.DefaultModel;
    public string EmbeddingRevision { get; set; } = string.Empty;

    internal string EmbeddingProfile => JsonSerializer.Serialize(new { EmbeddingModel, EmbeddingRevision, EmbeddingDimensions });

    /// <summary>Longest time one document may spend in extraction and indexing (ADR-0021 decision 8).</summary>
    public TimeSpan ExtractionTimeLimit { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>Largest document, in bytes, that extraction accepts. Larger content fails without retry.</summary>
    public long MaxContentBytes { get; set; } = 50L * 1024 * 1024;

    /// <summary>Wait between polls of the queue when it is empty.</summary>
    public TimeSpan IdleDelay { get; set; } = TimeSpan.FromSeconds(2);
}
