using System.Security.Claims;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Search;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

/// <summary>
/// Searches the passages the caller may read (BR-SEARCH-ONLY-WITHIN-SCOPE). Two routes share one handler (ADR-0026 decision 4):
/// the web route searches as the signed-in member, the agent route as the member whose request the live work token serves.
/// An agent never names a member, so it cannot search as anybody else.
/// </summary>
internal static class SearchKnowledge
{
    public const string WebPath = "/api/knowledge/search";
    public const string AgentPath = "/api/agent/knowledge/search";
    public const int MaxQueryLength = 500;
    public const int DefaultLimit = 8;
    public const int MaxLimit = 20;

    public static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost(WebPath, async (SearchKnowledgeRequest body, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                await dispatcher.Dispatch(new Query(null, body.Query, body.Limit), cancellationToken) is { } result
                    ? Answer(result)
                    : Results.Unauthorized())
            .RequireAuthorization()
            .WithTags("Knowledge")
            .Produces<SearchResult>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status503ServiceUnavailable);

        routes.MapPost(AgentPath, async (SearchKnowledgeRequest body, ClaimsPrincipal user, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                await dispatcher.Dispatch(new Query(AgentWorkAccess.SubjectOf(user), body.Query, body.Limit), cancellationToken) is { } result
                    ? Answer(result)
                    : Results.Conflict())
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Agent host")
            .Produces<SearchResult>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);
    }

    /// <summary>Knowledge reads closed by the removal gate answer 503; every other answer, including "meaning unavailable", is a 200 with its flags.</summary>
    private static IResult Answer(SearchResult result) =>
        result.ReadsOpen ? Results.Ok(result) : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

    /// <summary>A null <paramref name="Work"/> means the web route: the caller is the signed-in member.</summary>
    internal sealed record Query(WorkTokenSubject? Work, string Text, int? Limit) : IQuery<SearchResult?>;

    internal sealed class Validator : IValidator<Query>
    {
        public Task<ValidationResult> Validate(Query instance, CancellationToken cancellationToken)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(instance.Text)) errors.Add("knowledge.query_required");
            else if (instance.Text.Length > MaxQueryLength) errors.Add("knowledge.query_too_long");
            if (instance.Limit is < 1 or > MaxLimit) errors.Add("knowledge.limit_out_of_range");
            return Task.FromResult(errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]));
        }
    }

    /// <summary>Returns null when no member can be named: no signed-in member, or a work token that is no longer the live claim.</summary>
    internal sealed class Handler(ICurrentUser currentUser, IWorkRequesters requesters, IWorkModelCalls modelCalls, ScopeResolver resolver, KnowledgeSearch search)
        : IQueryHandler<Query, SearchResult?>
    {
        public async Task<SearchResult?> Handle(Query query, CancellationToken cancellationToken)
        {
            var member = query.Work is { } work
                ? await requesters.RequesterOfAsync(work.ItemId, work.Generation, cancellationToken)
                : currentUser.UserId;
            if (member is not { } id) return null;

            var scope = await resolver.ResolveAsync(new KnowledgeCaller(id), cancellationToken);
            var result = await search.SearchAsync(scope, query.Text, query.Limit ?? DefaultLimit, cancellationToken);

            // Passages are document content: from now on every call of the request is local only (ADR-0028 decision 4).
            if (query.Work is { } live && result.Passages.Count > 0)
                await modelCalls.MarkDocumentDerivedAsync(live.ItemId, live.Generation, cancellationToken);
            return result;
        }
    }
}
