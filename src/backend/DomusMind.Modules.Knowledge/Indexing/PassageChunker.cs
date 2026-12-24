using DomusMind.Modules.Knowledge.Extraction;

namespace DomusMind.Modules.Knowledge.Indexing;

internal interface IPassageChunker
{
    IReadOnlyList<PassageDraft> Chunk(ExtractedDocument document);
}

internal sealed class PassageChunker : IPassageChunker
{
    public const int MaxLength = 1000;

    public IReadOnlyList<PassageDraft> Chunk(ExtractedDocument document) => throw new NotImplementedException();
}
