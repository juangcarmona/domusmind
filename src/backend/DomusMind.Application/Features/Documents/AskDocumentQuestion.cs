using System.Text;
using System.Text.RegularExpressions;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Family;

namespace DomusMind.Application.Features.Documents;

public sealed record AskDocumentQuestionQuery(Guid FamilyId, Guid UserId, string Question, string? Locale,
    Guid? DocumentId, int? FileRevision) : IQuery<DocumentQuestionModel>;

internal sealed record DocumentQuestionScope(MemberId Member, Guid? DocumentId, int? FileRevision);

public sealed partial class AskDocumentQuestion(SearchDocumentContent search, IHerdDocumentAnswersClient? herd = null)
    : IQueryHandler<AskDocumentQuestionQuery, DocumentQuestionModel>
{
    public async Task<DocumentQuestionModel> Handle(AskDocumentQuestionQuery query, CancellationToken ct)
    {
        var question = query.Question?.Trim();
        if (string.IsNullOrEmpty(question) || Encoding.UTF8.GetByteCount(question) > HerdDocumentAnswerLimits.QuestionBytes)
            throw new DocumentException(400, "invalid_document_question");

        var scope = await search.ResolveQuestionScopeAsync(query, ct);
        if (herd is null) throw Unavailable();
        // The document protocol has no household civil-date context.
        if (RelativeDate().IsMatch(Whitespace().Replace(question.Normalize(), " ")))
            throw new DocumentException(422, "document_question_date_required");
        var hits = await search.SearchForQuestionAsync(query, scope, question, ct);
        if (hits.Count == 0) return new("insufficient_evidence", []);

        if (hits.Count > HerdDocumentAnswerLimits.EvidenceCount ||
            hits.Sum(hit => (long)Encoding.UTF8.GetByteCount(hit.Passage.Text)) > HerdDocumentAnswerLimits.EvidenceBytes)
            throw new DocumentException(413, "document_question_evidence_too_large");

        var byId = hits.ToDictionary(_ => Guid.NewGuid().ToString("N"));
        var sourceRevisions = hits.Select(hit => hit.Evidence).Distinct().ToArray();
        var evidence = byId.Select(pair => new HerdDocumentEvidence(pair.Key, pair.Value.Passage.Text)).ToArray();
        await search.RequireCurrentQuestionEvidenceAsync(query, scope, sourceRevisions, ct);
        var answer = await herd.AnswerAsync(new(query.FamilyId, scope.Member.Value, question,
            QuestionLocale(query.Locale), evidence), ct);
        // A revocation or replacement of any supplied evidence invalidates the whole answer.
        await search.RequireCurrentQuestionEvidenceAsync(query, scope, sourceRevisions, ct);

        if (answer is { Status: "insufficient_evidence", Quotes.Count: 0 }) return new(answer.Status, []);
        if (answer is not { Status: "answered", Quotes.Count: > 0 and <= HerdDocumentAnswerLimits.QuoteCount })
            throw Unavailable();

        var citations = new List<DocumentContentPassageModel>();
        foreach (var quote in answer.Quotes)
        {
            if (quote is null || string.IsNullOrEmpty(quote.EvidenceId) || !byId.TryGetValue(quote.EvidenceId, out var hit) ||
                string.IsNullOrWhiteSpace(quote.Text) || Encoding.UTF8.GetByteCount(quote.Text) > HerdDocumentAnswerLimits.QuoteBytes ||
                !hit.Passage.Text.Contains(quote.Text, StringComparison.Ordinal))
                throw Unavailable();

            var citation = hit.Passage with { Text = quote.Text };
            if (citations.Contains(citation)) throw Unavailable();
            citations.Add(citation);
        }

        return new(answer.Status, citations);
    }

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

    private static string QuestionLocale(string? locale) =>
        locale is { Length: > 0 and <= 16 } && locale.All(character => char.IsAsciiLetterOrDigit(character) || character == '-')
            ? locale : "en";

    private static DocumentException Unavailable() => new(503, "document_question_unavailable");
}
