using System.Globalization;
using System.Security.Claims;
using DomusMind.Agents.Contracts;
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
/// the web route searches as the signed-in member, the agent route as the member whose request the live work token serves,
/// read from the principal the core derives on every call (ADR-0022 decision 3). An agent never names a member, so it
/// cannot search as anybody else, and only an agent granted <c>search_knowledge</c> may search at all.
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

        routes.MapPost(AgentPath, async (
                SearchKnowledgeRequest body, ClaimsPrincipal user, IAgentAuthority authority, IWorkLeases leases, IWorkModelCalls modelCalls, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
            {
                var derived = await authority.DeriveAsync(AgentWorkAccess.SubjectOf(user), cancellationToken);
                if (derived.Principal is not { } principal) return Refusal(derived.Refusal);

                // A tool that is not granted is refused with an empty 403, whether or not the tool exists.
                if (!principal.MayUse(ToolNames.SearchKnowledge)) return Results.StatusCode(StatusCodes.Status403Forbidden);

                // Only a claim that is still running searches: a finished part's token grants nothing.
                if (!await leases.IsCurrentAsync(principal.ItemId, principal.Generation, cancellationToken)) return Results.Conflict();
                if (await dispatcher.Dispatch(new Query(principal, body.Query, body.Limit), cancellationToken) is not { } result)
                    return Results.Conflict();

                // Passages are document content: from now on every call of the request is local only (ADR-0028 decision 4).
                // The mark is a write, so it lives in this route and not in the query handler (ADR-0001).
                var evidence = result.Passages.Where(passage => passage.OwningModule == "documents")
                    .Select(passage => new AgentDocumentVersion(passage.SourceId, passage.Version)).Distinct().ToArray();
                if (evidence.Length > 0
                    && !await modelCalls.MarkDocumentDerivedAsync(principal.ItemId, principal.Generation, cancellationToken, evidence))
                    return Results.Conflict();

                return await leases.IsCurrentAsync(principal.ItemId, principal.Generation, cancellationToken)
                    ? Answer(result)
                    : Results.Conflict();
            })
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Agent host")
            .Produces<SearchResult>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);
    }

    private static IResult Refusal(AgentRefusal? refusal) => refusal switch
    {
        AgentRefusal.Unauthorized => Results.Unauthorized(),
        AgentRefusal.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
        AgentRefusal.NotFound => Results.NotFound(),
        _ => Results.Conflict(),
    };

    /// <summary>Knowledge reads closed by the removal gate answer 503; every other answer, including "meaning unavailable", is a 200 with its flags.</summary>
    private static IResult Answer(SearchResult result) =>
        result.ReadsOpen ? Results.Ok(result) : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

    /// <summary>A null <paramref name="Agent"/> means the web route: the caller is the signed-in member.</summary>
    internal sealed record Query(AgentPrincipal? Agent, string Text, int? Limit) : IQuery<SearchResult?>;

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

    /// <summary>Returns null when no member can be named: no signed-in member on the web route.</summary>
    internal sealed class Handler(ICurrentUser currentUser, ScopeResolver resolver, KnowledgeSearch search, IEnumerable<IDocumentCitationSource> citations)
        : IQueryHandler<Query, SearchResult?>
    {
        public async Task<SearchResult?> Handle(Query query, CancellationToken cancellationToken)
        {
            var member = query.Agent?.MemberId ?? currentUser.UserId;
            if (member is not { } id) return null;

            var scope = await resolver.ResolveAsync(new KnowledgeCaller(id), cancellationToken);
            var result = await search.SearchAsync(scope, query.Text, query.Limit ?? DefaultLimit, cancellationToken);
            if (query.Agent is null || result.Passages.Count == 0) return result;

            var versions = result.Passages.Where(passage => passage.OwningModule == "documents").Select(VersionOf).Distinct().ToArray();
            if (versions.Length == 0) return result;
            var approved = new Dictionary<PermittedVersion, DocumentCitationTarget>();
            foreach (var source in citations)
                foreach (var pair in await source.ResolveAsync(new KnowledgeCaller(id), versions, cancellationToken))
                    approved.TryAdd(pair.Key, pair.Value);

            var cited = new List<SearchPassage>(result.Passages.Count);
            foreach (var passage in result.Passages)
            {
                if (passage.OwningModule != "documents")
                    cited.Add(passage);
                else if (approved.TryGetValue(VersionOf(passage), out var target) &&
                    passage.Place.StartsWith("page ", StringComparison.Ordinal) &&
                    int.TryParse(passage.Place.AsSpan(5), NumberStyles.None, CultureInfo.InvariantCulture, out var page) && page > 0)
                    cited.Add(passage with
                    {
                        DocumentTitle = target.Title,
                        DocumentUrl = FormattableString.Invariant($"{target.RevisionUrl}&page={page}"),
                    });
            }

            return result with { Passages = cited };
        }
        private static PermittedVersion VersionOf(SearchPassage passage) =>
            new(passage.OwningModule, passage.SourceId, passage.Version);
    }
}
