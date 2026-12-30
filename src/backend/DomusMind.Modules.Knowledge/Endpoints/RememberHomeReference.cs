using System.Security.Claims;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Knowledge.RememberedFacts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

internal static class RememberHomeReference
{
    private static readonly AgentToolRequirement RequiredTool = new(ToolNames.RememberHomeReference);

    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost(RecallHomeReference.Path, async (ClaimsPrincipal user, IAgentAuthority authority, IPrivateAgentRequests requests,
                ICommandDispatcher dispatcher, CancellationToken ct) =>
                await HomeReferenceWork.RunAsync(AgentWorkAccess.SubjectOf(user), authority, requests, RequiredTool,
                    request => dispatcher.Dispatch(new Command(request), ct), ct))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithMetadata(RequiredTool)
            .WithTags("Agent host").Produces<HomeReferenceToolResponse>()
            .Produces(401).Produces(403).Produces(404).Produces(409);

    internal sealed record Command(PrivateAgentRequest Request) : ICommand<HomeReferenceToolResponse>;

    internal sealed class Handler(HomeReferenceFacts facts) : ICommandHandler<Command, HomeReferenceToolResponse>
    {
        public Task<HomeReferenceToolResponse> Handle(Command message, CancellationToken ct) => facts.RememberAsync(message.Request, ct);
    }
}
