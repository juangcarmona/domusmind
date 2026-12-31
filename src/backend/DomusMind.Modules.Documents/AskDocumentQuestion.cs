using DomusMind.Modules.Documents.Persistence;
using DomusMind.Modules.Documents.Contracts;
using System.Text;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Documents;

internal static class AskDocumentQuestion
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/families/{familyId:guid}/documents/questions",
                async (Guid familyId, DocumentQuestionRequest request, HttpContext http, ICurrentUser user,
                    IQueryDispatcher queries, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try
                    {
                        return Results.Ok(await queries.Dispatch(new Query(familyId, user.UserId!.Value,
                            request.Question, request.Locale, request.DocumentId, request.FileRevision), ct));
                    }
                    catch (DocumentException error)
                    {
                        return Results.Json(new { code = error.Code }, statusCode: error.Status);
                    }
                })
            .RequireAuthorization()
            .WithMetadata(new RequestSizeLimitAttribute(16 * 1024))
            .WithTags("DocumentsContentIndex")
            .Produces<DocumentQuestionModel>(StatusCodes.Status200OK);

    internal sealed record Query(Guid FamilyId, Guid UserId, string Question, string? Locale,
        Guid? DocumentId, int? FileRevision) : IQuery<DocumentQuestionModel>;

    internal sealed class Handler(DocumentContentSearch search, IHerdDocumentAnswersClient? herd = null,
        TimeProvider? time = null, IDocumentFamilyTimeZoneReader? zones = null, IDocumentAnswerComposer? native = null)
        : IQueryHandler<Query, DocumentQuestionModel>
    {
        public async Task<DocumentQuestionModel> Handle(Query query, CancellationToken ct)
        {
            var question = query.Question?.Trim();
            if (string.IsNullOrEmpty(question) || Encoding.UTF8.GetByteCount(question) > HerdDocumentAnswerLimits.QuestionBytes)
                throw new DocumentException(400, "invalid_document_question");

            var searchRequest = new DocumentQuestionSearchRequest(query.FamilyId, query.UserId,
                query.DocumentId, query.FileRevision);
            var scope = await search.ResolveQuestionScopeAsync(searchRequest, ct);
            if (!(native?.PersonalQuestionsEnabled ?? (herd?.PersonalQuestionsEnabled == true)))
                throw DocumentAnswerEvidence.Unavailable();
            var resolved = await DocumentQuestionDates.ResolveAsync(
                zones, query.FamilyId, question,
                QuestionLocale(query.Locale), (time ?? TimeProvider.System).GetUtcNow(), ct);
            question = resolved.Text;
            var hits = await search.SearchForQuestionAsync(searchRequest, scope, question, ct);
            if (hits.Count == 0)
                return new(await search.QuestionStatusWithoutEvidenceAsync(searchRequest, scope, ct), [], resolved.DateLabel);

            var evidence = new DocumentAnswerEvidence(hits);
            await search.RequireCurrentQuestionEvidenceAsync(searchRequest, scope, evidence.Revisions, ct);
            DocumentAnswerDraft? answer;
            if (native is not null)
                answer = await native.ComposeAsync(question, QuestionLocale(query.Locale), evidence.Excerpts, ct);
            else
            {
                var response = await herd!.AnswerAsync(new(query.FamilyId, scope.Member.Value, question,
                    QuestionLocale(query.Locale), evidence.Excerpts.Select(item => new HerdDocumentEvidence(item.Id, item.Text)).ToArray()), ct);
                answer = response is null ? null : new DocumentAnswerDraft(response.Status,
                    response.Quotes.Select(quote => quote is null ? null : new DocumentAnswerQuote(quote.EvidenceId, quote.Text)).ToArray());
            }
            await search.RequireCurrentQuestionEvidenceAsync(searchRequest, scope, evidence.Revisions, ct);
            return evidence.Resolve(answer) with { DateLabel = resolved.DateLabel };
        }

        private static string QuestionLocale(string? locale) =>
            locale is { Length: > 0 and <= 16 } && locale.All(character => char.IsAsciiLetterOrDigit(character) || character == '-')
                ? locale : "en";
    }
}
