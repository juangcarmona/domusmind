using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Skills;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Reads the current owner opt-in before a live proposal makes an automatic transition.</summary>
internal static class GetSkillAutoActivationPermission
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapGet("/skills/auto-activation", async (
                Guid id, HttpContext http, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(http.AgentPrincipal()), cancellationToken)).ToHttp(Results.Ok))
            .Produces<SkillAutoActivationPermission>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Query(AgentPrincipal Principal) : IQuery<CallResult<SkillAutoActivationPermission>>;

    internal sealed class Handler(PlatformSettings settings, IWorkLeases leases) : IQueryHandler<Query, CallResult<SkillAutoActivationPermission>>
    {
        public async Task<CallResult<SkillAutoActivationPermission>> Handle(Query query, CancellationToken cancellationToken)
        {
            if (query.Principal.Kind != SkillWorkKinds.Proposal)
                return CallResult<SkillAutoActivationPermission>.Failed(CallStatus.Forbidden);
            if (!await leases.IsCurrentAsync(query.Principal.ItemId, query.Principal.Generation, cancellationToken))
                return CallResult<SkillAutoActivationPermission>.Failed(CallStatus.Conflict);
            return CallResult<SkillAutoActivationPermission>.Ok(
                new SkillAutoActivationPermission(await settings.AutoActivationAsync(cancellationToken)));
        }
    }
}
