using DomusMind.Agents.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

internal static class InvokeTelegramTool
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapPost("/telegram-tools", async (
            Guid id, HttpContext http, TelegramToolCall call, TelegramPlanning work, CancellationToken ct) =>
        {
            if (string.IsNullOrEmpty(call.Name) || call.Name.Length > 64
                || call.Arguments.ValueKind != System.Text.Json.JsonValueKind.Object
                || call.Arguments.GetRawText().Length > 4096) return Results.BadRequest();
            return (await work.InvokeAsync(http.AgentPrincipal(), call, ct)).ToHttp(result => Results.Ok(result));
        })
        .RequireTool(TelegramToolNames.Invoke)
        .Produces<TelegramToolResponse>()
        .Produces(400).Produces(401).Produces(403).Produces(404).Produces(409).Produces(429);
}
