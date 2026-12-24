using System.Text.RegularExpressions;
using DomusMind.Modules.Knowledge.Extraction;

namespace DomusMind.Modules.Knowledge.Indexing;

internal interface IPassageChunker
{
    IReadOnlyList<PassageDraft> Chunk(ExtractedDocument document);
}

/// <summary>
/// Splits each section into passages of at most <see cref="MaxLength"/> characters at sentence ends, so a passage stays
/// readable and keeps the place of its section. A sentence longer than the limit is cut at the limit. Chunk size is measured
/// on synthetic text only (gap recorded in the #448 evidence).
/// </summary>
internal sealed partial class PassageChunker : IPassageChunker
{
    public const int MaxLength = 1000;

    public IReadOnlyList<PassageDraft> Chunk(ExtractedDocument document)
    {
        var passages = new List<PassageDraft>();
        foreach (var section in document.Sections)
        {
            var text = Whitespace().Replace(section.Text, " ").Trim();
            if (text.Length == 0) continue;
            passages.AddRange(Split(text).Select(chunk => new PassageDraft(section.Place, chunk)));
        }

        return passages;
    }

    private static IEnumerable<string> Split(string text)
    {
        var current = new System.Text.StringBuilder();
        foreach (var sentence in SentenceEnd().Split(text))
        {
            foreach (var piece in sentence.Chunk(MaxLength).Select(c => new string(c)))
            {
                if (current.Length > 0 && current.Length + 1 + piece.Length > MaxLength)
                {
                    yield return current.ToString();
                    current.Clear();
                }

                if (current.Length > 0) current.Append(' ');
                current.Append(piece);
            }
        }

        if (current.Length > 0) yield return current.ToString();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex SentenceEnd();
}
