using System.Security.Claims;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Knowledge.RememberedFacts;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

internal static class ManageHomeReferences
{
    internal const string AgentPath = "/api/agent/knowledge/home-reference";
    internal const string WebPath = "/api/knowledge/home-references";
    private static readonly AgentToolRequirement RecallTool = new(ToolNames.RecallHomeReference);
    private static readonly AgentToolRequirement RememberTool = new(ToolNames.RememberHomeReference);

    internal static void MapEndpoints(IEndpointRouteBuilder routes)
    {
        routes.MapGet(AgentPath, async (ClaimsPrincipal user, IAgentAuthority authority, IPrivateAgentRequests requests,
                IQueryDispatcher dispatcher, CancellationToken ct) =>
                await ForLivePrivateRequest(user, authority, requests, RecallTool,
                    request => dispatcher.Dispatch(new Recall(request), ct), ct))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithMetadata(RecallTool)
            .WithTags("Agent host").Produces<HomeReferenceToolResponse>()
            .Produces(401).Produces(403).Produces(404).Produces(409);

        routes.MapPost(AgentPath, async (ClaimsPrincipal user, IAgentAuthority authority, IPrivateAgentRequests requests,
                ICommandDispatcher dispatcher, CancellationToken ct) =>
                await ForLivePrivateRequest(user, authority, requests, RememberTool,
                    request => dispatcher.Dispatch(new Remember(request), ct), ct))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithMetadata(RememberTool)
            .WithTags("Agent host").Produces<HomeReferenceToolResponse>()
            .Produces(401).Produces(403).Produces(404).Produces(409);

        routes.MapGet(WebPath, async (ICurrentUser user, IUserFamilyAccessReader households, IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                if (user.UserId is not { } account) return Results.Unauthorized();
                if (await households.GetFamilyIdForUserAsync(account, ct) is not { } family) return Results.StatusCode(403);
                return await dispatcher.Dispatch(new List(family, account), ct) is { } facts
                    ? Results.Ok(facts)
                    : Results.StatusCode(503);
            })
            .RequireAuthorization().WithTags("Knowledge").Produces<IReadOnlyList<RememberedHomeReferenceView>>()
            .Produces(401).Produces(403).Produces(503);

        routes.MapDelete(WebPath + "/{id:guid}", async (Guid id, ICurrentUser user, IUserFamilyAccessReader households,
                ICommandDispatcher dispatcher, CancellationToken ct) =>
            {
                if (user.UserId is not { } account) return Results.Unauthorized();
                if (await households.GetFamilyIdForUserAsync(account, ct) is not { } family) return Results.StatusCode(403);
                return await dispatcher.Dispatch(new Remove(family, account, id), ct)
                    ? Results.NoContent()
                    : Results.NotFound();
            })
            .RequireAuthorization().WithTags("Knowledge").Produces(204).Produces(401).Produces(403).Produces(404);
    }

    private static async Task<IResult> ForLivePrivateRequest(ClaimsPrincipal user, IAgentAuthority authority,
        IPrivateAgentRequests requests, AgentToolRequirement tool, Func<PrivateAgentRequest, Task<HomeReferenceToolResponse>> dispatch, CancellationToken ct)
    {
        var subject = AgentWorkAccess.SubjectOf(user);
        var derived = await authority.DeriveAsync(subject, ct);
        if (derived.Principal is not { } principal) return Refusal(derived.Refusal);
        if (!tool.Allows(principal) || await requests.ReadAsync(principal, ct) is not { } request)
            return Results.StatusCode(403);

        var result = await dispatch(request);
        var current = await authority.DeriveAsync(subject, ct);
        return current.Principal is { } stillAllowed && tool.Allows(stillAllowed)
            ? Results.Ok(result)
            : Refusal(current.Refusal ?? AgentRefusal.Forbidden);
    }

    private static IResult Refusal(AgentRefusal? reason) => reason switch
    {
        AgentRefusal.Unauthorized => Results.Unauthorized(),
        AgentRefusal.Forbidden => Results.StatusCode(403),
        AgentRefusal.NotFound => Results.NotFound(),
        _ => Results.Conflict(),
    };

    internal sealed record Recall(PrivateAgentRequest Request) : IQuery<HomeReferenceToolResponse>;
    internal sealed record Remember(PrivateAgentRequest Request) : ICommand<HomeReferenceToolResponse>;
    internal sealed record List(Guid Family, Guid Account) : IQuery<IReadOnlyList<RememberedHomeReferenceView>?>;
    internal sealed record Remove(Guid Family, Guid Account, Guid Id) : ICommand<bool>;

    internal sealed class Handler(HomeReferenceFacts facts)
        : IQueryHandler<Recall, HomeReferenceToolResponse>, ICommandHandler<Remember, HomeReferenceToolResponse>,
          IQueryHandler<List, IReadOnlyList<RememberedHomeReferenceView>?>, ICommandHandler<Remove, bool>
    {
        public Task<HomeReferenceToolResponse> Handle(Recall query, CancellationToken ct) => facts.RecallAsync(query.Request, ct);
        public Task<HomeReferenceToolResponse> Handle(Remember command, CancellationToken ct) => facts.RememberAsync(command.Request, ct);
        public Task<IReadOnlyList<RememberedHomeReferenceView>?> Handle(List query, CancellationToken ct) => facts.ListAsync(query.Family, query.Account, ct);
        public Task<bool> Handle(Remove command, CancellationToken ct) => facts.RemoveAsync(command.Family, command.Account, command.Id, ct);
    }
}
