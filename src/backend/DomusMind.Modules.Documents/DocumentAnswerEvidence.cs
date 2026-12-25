using DomusMind.Modules.Documents.Contracts;
using System.Text;
using System.Text.RegularExpressions;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Contracts.Documents;

namespace DomusMind.Application.Features.Documents;

internal sealed partial class DocumentAnswerEvidence
{
    private readonly Dictionary<string, GroupDocumentPassage> _byId;

    internal DocumentAnswerEvidence(IReadOnlyList<GroupDocumentPassage> hits)
    {
        if (hits.Count > HerdDocumentAnswerLimits.EvidenceCount ||
            hits.Sum(hit => (long)Encoding.UTF8.GetByteCount(hit.Passage.Text)) > HerdDocumentAnswerLimits.EvidenceBytes)
            throw new DocumentException(413, "document_question_evidence_too_large");

        _byId = hits.ToDictionary(_ => Guid.NewGuid().ToString("N"));
        Revisions = hits.Select(hit => hit.Evidence).Distinct().ToArray();
        Excerpts = _byId.Select(pair => new HerdDocumentEvidence(pair.Key, pair.Value.Passage.Text)).ToArray();
    }

    internal IReadOnlyList<GroupDocumentEvidence> Revisions { get; }
    internal IReadOnlyList<HerdDocumentEvidence> Excerpts { get; }

    internal DocumentQuestionModel Resolve(HerdDocumentAnswer? answer)
    {
        if (answer is { Status: "insufficient_evidence", Quotes.Count: 0 }) return new(answer.Status, []);
        if (answer is not { Status: "answered", Quotes.Count: > 0 and <= HerdDocumentAnswerLimits.QuoteCount })
            throw Unavailable();

        var citations = new List<DocumentContentPassageModel>();
        foreach (var quote in answer.Quotes)
        {
            if (quote is null || string.IsNullOrEmpty(quote.EvidenceId) || !_byId.TryGetValue(quote.EvidenceId, out var hit) ||
                string.IsNullOrWhiteSpace(quote.Text) || Encoding.UTF8.GetByteCount(quote.Text) > HerdDocumentAnswerLimits.QuoteBytes ||
                !hit.Passage.Text.Contains(quote.Text, StringComparison.Ordinal))
                throw Unavailable();

            var citation = hit.Passage with { Text = quote.Text };
            if (citations.Contains(citation)) throw Unavailable();
            citations.Add(citation);
        }

        return new(answer.Status, citations);
    }

    // The document protocol has no household civil-date context.
    internal static bool RequiresConcreteDate(string question) =>
        RelativeDate().IsMatch(Whitespace().Replace(question.Normalize(), " "));

    internal static DocumentException Unavailable() => new(503, "document_question_unavailable");

    [GeneratedRegex(
        @"\b(?:today|yesterday|tomorrow|tonight|hoy|ayer|anoche|anteayer|antier)\b"
        + @"|\b(?:this|next|last) (?:morning|afternoon|evening|week|month|year|monday|tuesday|wednesday|thursday|friday|saturday|sunday)\b"
        + @"|\b(?:esta (?:semana|tarde|noche)|la semana (?:pasada|que viene)|la próxima semana)\b"
        + @"|\b(?:este|próximo|pasado) (?:mes|año|lunes|martes|miércoles|jueves|viernes|sábado|domingo)\b"
        + @"|(?<!la )(?<!media )\bma[nñ]ana\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RelativeDate();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
