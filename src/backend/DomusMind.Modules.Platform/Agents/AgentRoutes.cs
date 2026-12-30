using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// The only way to map an agent route (ADR-0022 decision 3). <see cref="MapAgentRoutes"/> is the group under
/// <c>/api/agent</c>; <see cref="MapWorkItemRoutes"/> adds the routes about one claimed item, whose filter checks that the
/// work token names that item and derives the principal from the stored item before any handler runs.
/// </summary>
internal static class AgentRoutes
{
    private const string PrincipalKey = "domusmind.agent.principal";

    public static RouteGroupBuilder MapAgentRoutes(this IEndpointRouteBuilder routes) =>
        routes.MapGroup("/api/agent").WithTags("Agent host");

    public static RouteGroupBuilder MapWorkItemRoutes(this RouteGroupBuilder group)
    {
        var items = group.MapGroup("/work/{id:guid}");
        items.RequireAuthorization(AgentHostAuth.WorkPolicy);
        items.AddEndpointFilter<AgentPrincipalFilter>();
        return items;
    }

    /// <summary>The principal the route group derived for this call. Only valid on a route of <see cref="MapWorkItemRoutes"/>.</summary>
    public static AgentPrincipal AgentPrincipal(this HttpContext http) =>
        http.Items[PrincipalKey] as AgentPrincipal
        ?? throw new InvalidOperationException("The route is not mapped through MapWorkItemRoutes, so no agent principal was derived.");

    /// <summary>
    /// Refuses with 403 and an empty body when the agent's allowlist does not hold <paramref name="tool"/>. A tool that is not
    /// allowed and a tool that does not exist answer alike, so the refusal does not reveal which tools exist.
    /// </summary>
    public static RouteHandlerBuilder RequireTool(this RouteHandlerBuilder builder, string tool) =>
        builder.AddEndpointFilter(async (context, next) =>
            context.HttpContext.AgentPrincipal().MayUse(tool)
                ? await next(context)
                : Results.StatusCode(StatusCodes.Status403Forbidden))
            .WithMetadata(new AgentToolRequirement(tool));

    /// <summary>Declares that a route runs the work item itself and so needs no tool. A guardrail refuses an agent route that declares neither.</summary>
    public static RouteHandlerBuilder NeedsNoTool(this RouteHandlerBuilder builder, string reason) =>
        builder.WithMetadata(new AgentToolExemption(reason));

    private sealed class AgentPrincipalFilter : IEndpointFilter
    {
        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            var http = context.HttpContext;
            var subject = DomusMind.Modules.Platform.Contracts.AgentWorkAccess.SubjectOf(http.User);
            var routeItem = Guid.TryParse(http.GetRouteValue("id")?.ToString(), out var id) ? id : (Guid?)null;
            if (subject is null || routeItem != subject.ItemId)
                return Results.StatusCode(StatusCodes.Status403Forbidden);

            var derived = await http.RequestServices.GetRequiredService<IAgentAuthority>().DeriveAsync(subject, http.RequestAborted);
            if (derived.Principal is not { } principal) return Refusal(derived.Refusal);

            var metadata = http.GetEndpoint()?.Metadata;
            if (principal.Kind == TelegramPlanningWork.Kind && metadata?.GetMetadata<AgentToolRequirement>() is null
                && metadata?.GetMetadata<AgentToolExemption>() is null)
                return Results.StatusCode(StatusCodes.Status403Forbidden);

            http.Items[PrincipalKey] = principal;
            return await next(context);
        }

        private static IResult Refusal(AgentRefusal? refusal) => refusal switch
        {
            AgentRefusal.Unauthorized => Results.Unauthorized(),
            AgentRefusal.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
            AgentRefusal.NotFound => Results.NotFound(),
            _ => Results.Conflict(),
        };
    }
}
