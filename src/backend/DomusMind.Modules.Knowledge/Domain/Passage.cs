namespace DomusMind.Modules.Knowledge.Domain;

/// <summary>A searchable passage of one source version. It names its source, version and place; the embedding and the text-search vector are stored beside the text.</summary>
internal sealed class Passage
{
    public PassageId Id { get; set; }
    public KnowledgeSourceId SourceRef { get; set; }
    public string Version { get; set; } = string.Empty;
    public int Ordinal { get; set; }
    public string Place { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}
