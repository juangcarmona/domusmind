namespace DomusMind.Modules.Knowledge;

/// <summary>Configuration section "Knowledge".</summary>
internal sealed class KnowledgeOptions
{
    public const string Section = "Knowledge";

    /// <summary>Longest time one document may spend in extraction and indexing (ADR-0021 decision 8).</summary>
    public TimeSpan ExtractionTimeLimit { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>Wait between polls of the queue when it is empty.</summary>
    public TimeSpan IdleDelay { get; set; } = TimeSpan.FromSeconds(2);
}
