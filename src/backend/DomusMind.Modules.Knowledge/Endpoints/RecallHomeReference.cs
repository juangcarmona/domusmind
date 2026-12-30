using System.Security.Claims;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Knowledge.RememberedFacts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

internal static class RecallHomeReference
{
    internal const string Path = "/api/agent/knowledge/home-reference";
    private static readonly AgentToolRequirement RequiredTool = new(ToolNames.RecallHomeReference);

    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet(Path, async (ClaimsPrincipal user, IAgentAuthority authority, IPrivateAgentRequests requests,
                IQueryDispatcher dispatcher, CancellationToken ct) =>
                await HomeReferenceWork.RunAsync(AgentWorkAccess.SubjectOf(user), authority, requests, RequiredTool,
                    request => dispatcher.Dispatch(new Query(request), ct), ct))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithMetadata(RequiredTool)
            .WithTags("Agent host").Produces<HomeReferenceToolResponse>()
            .Produces(401).Produces(403).Produces(404).Produces(409);

    internal sealed record Query(PrivateAgentRequest Request) : IQuery<HomeReferenceToolResponse>;

    internal sealed class Handler(HomeReferenceFacts facts) : IQueryHandler<Query, HomeReferenceToolResponse>
    {
        public Task<HomeReferenceToolResponse> Handle(Query message, CancellationToken ct) => facts.RecallAsync(message.Request, ct);
    }
}
