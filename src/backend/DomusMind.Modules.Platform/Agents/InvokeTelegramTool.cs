using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

internal static class InvokeTelegramTool
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapPost("/telegram-tools", async (
            Guid id, HttpContext http, TelegramToolCall call, ICommandDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.Dispatch(new Command(http.AgentPrincipal(), call), ct)).ToHttp(Results.Ok))
        .RequireTool(TelegramToolNames.Invoke)
        .Produces<TelegramToolResponse>()
        .Produces(400).Produces(401).Produces(403).Produces(404).Produces(409).Produces(429);

    internal sealed record Command(AgentPrincipal Principal, TelegramToolCall Call) : ICommand<CallResult<TelegramToolResponse>>;

    internal sealed class Handler(TelegramPlanning work) : ICommandHandler<Command, CallResult<TelegramToolResponse>>
    {
        public Task<CallResult<TelegramToolResponse>> Handle(Command command, CancellationToken ct)
        {
            var call = command.Call;
            if (string.IsNullOrEmpty(call.Name) || call.Name.Length > 64 || call.Arguments.ValueKind != JsonValueKind.Object
                || call.Arguments.GetRawText().Length > 4096)
                return Task.FromResult(CallResult<TelegramToolResponse>.Failed(CallStatus.Invalid));
            return work.InvokeAsync(command.Principal, call, ct);
        }
    }
}
