namespace DomusMind.Modules.Knowledge.Domain;

/// <summary>A source another module owns (a document version, a contact, a fact) as Knowledge indexes it. Only its identity and current version live here.</summary>
internal sealed class KnowledgeSource
{
    public KnowledgeSourceId Id { get; set; }
    public string OwningModule { get; set; } = string.Empty;
    public string SourceId { get; set; } = string.Empty;
    public string CurrentVersion { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public int[]? MissingPages { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
