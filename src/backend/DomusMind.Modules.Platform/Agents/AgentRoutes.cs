using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Placeholder for the agent route group; the Green step replaces it.</summary>
internal static class AgentRoutes
{
    public static RouteGroupBuilder MapAgentRoutes(this IEndpointRouteBuilder routes) => throw new NotImplementedException();

    public static RouteGroupBuilder MapWorkItemRoutes(this RouteGroupBuilder group) => throw new NotImplementedException();

    public static AgentPrincipal AgentPrincipal(this HttpContext http) => throw new NotImplementedException();

    public static RouteHandlerBuilder RequireTool(this RouteHandlerBuilder builder, string tool) => throw new NotImplementedException();
}
