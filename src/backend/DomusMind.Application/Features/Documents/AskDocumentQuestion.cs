using System.Text;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Family;

namespace DomusMind.Application.Features.Documents;

public sealed record AskDocumentQuestionQuery(Guid FamilyId, Guid UserId, string Question, string? Locale,
    Guid? DocumentId, int? FileRevision) : IQuery<DocumentQuestionModel>;

internal sealed record DocumentQuestionScope(MemberId Member, Guid? DocumentId, int? FileRevision);

public sealed class AskDocumentQuestion(SearchDocumentContent search, IHerdDocumentAnswersClient? herd = null,
    IDomusMindDbContext? db = null, TimeProvider? time = null)
    : IQueryHandler<AskDocumentQuestionQuery, DocumentQuestionModel>
{
    public async Task<DocumentQuestionModel> Handle(AskDocumentQuestionQuery query, CancellationToken ct)
    {
        var question = query.Question?.Trim();
        if (string.IsNullOrEmpty(question) || Encoding.UTF8.GetByteCount(question) > HerdDocumentAnswerLimits.QuestionBytes)
            throw new DocumentException(400, "invalid_document_question");

        var scope = await search.ResolveQuestionScopeAsync(query, ct);
        if (herd is null || !herd.PersonalQuestionsEnabled) throw DocumentAnswerEvidence.Unavailable();
        var resolved = await DocumentQuestionDates.ResolveAsync(db, query.FamilyId, question,
            QuestionLocale(query.Locale), (time ?? TimeProvider.System).GetUtcNow(), ct);
        question = resolved.Text;
        var hits = await search.SearchForQuestionAsync(query, scope, question, ct);
        if (hits.Count == 0) return new("insufficient_evidence", [], resolved.DateLabel);

        var evidence = new DocumentAnswerEvidence(hits);
        await search.RequireCurrentQuestionEvidenceAsync(query, scope, evidence.Revisions, ct);
        var answer = await herd.AnswerAsync(new(query.FamilyId, scope.Member.Value, question,
            QuestionLocale(query.Locale), evidence.Excerpts), ct);
        await search.RequireCurrentQuestionEvidenceAsync(query, scope, evidence.Revisions, ct);
        return evidence.Resolve(answer) with { DateLabel = resolved.DateLabel };
    }

    private static string QuestionLocale(string? locale) =>
        locale is { Length: > 0 and <= 16 } && locale.All(character => char.IsAsciiLetterOrDigit(character) || character == '-')
            ? locale : "en";

}
