using System.Security.Claims;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Knowledge.RememberedFacts;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

internal static class RecallRememberedFacts
{
    internal const string Path = "/api/agent/knowledge/remembered-facts";
    private static readonly AgentToolRequirement RequiredTool = new(ToolNames.RecallRememberedFacts);

    internal static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapPost(Path,
            async (RecallRememberedFactsRequest request, ClaimsPrincipal user, IAgentAuthority authority,
                IRememberedFactWork work, IRememberedFactEvidence evidence, IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                var subject = AgentWorkAccess.SubjectOf(user);
                var decision = await authority.DeriveAsync(subject, ct);
                if (decision.Principal is not { } agent) return Refuse(decision.Refusal);
                if (!RequiredTool.Allows(agent) || await work.AudienceAsync(agent, ct) is not { } audience)
                    return Results.StatusCode(403);
                if (string.IsNullOrWhiteSpace(request.Query) || request.Query.Length > 240)
                    return Results.BadRequest();

                if (!await work.TrySpendAsync(agent, ct)) return Results.StatusCode(429);
                var outcome = await dispatcher.Dispatch(new Query(audience, request.Query), ct);
                if (outcome is null) return Results.StatusCode(503);
                if ((await authority.DeriveAsync(subject, ct)).Principal is not { } current
                    || !RequiredTool.Allows(current) || await work.AudienceAsync(current, ct) != audience
                    || !await work.TrackAsync(current, outcome.Evidence, ct)
                    || !await evidence.IsCurrentAsync(audience, outcome.Evidence, ct))
                    return Results.Conflict();
                return Results.Ok(outcome.Payload);
            })
        .RequireAuthorization(AgentWorkAccess.Policy).WithMetadata(RequiredTool)
        .WithTags("Agent host").Produces<RecallRememberedFactsResponse>()
        .Produces(400).Produces(401).Produces(403).Produces(404).Produces(409).Produces(429).Produces(503);

    private static IResult Refuse(AgentRefusal? reason) => reason switch
    {
        AgentRefusal.Unauthorized => Results.Unauthorized(),
        AgentRefusal.Forbidden => Results.StatusCode(403),
        AgentRefusal.NotFound => Results.NotFound(),
        _ => Results.Conflict(),
    };

    internal sealed record Query(RememberedFactAudience Audience, string Text) : IQuery<FactLookup?>;

    internal sealed class Handler(RememberedFactReader reader) : IQueryHandler<Query, FactLookup?>
    {
        public Task<FactLookup?> Handle(Query query, CancellationToken ct) => reader.FindAsync(query.Audience, query.Text, ct);
    }
}
