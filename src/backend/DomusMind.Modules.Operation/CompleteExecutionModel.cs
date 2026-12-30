using System.Text.Json.Nodes;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.ModelGateway.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Node mTLS identifies the executor; the record derives work authority. No work token or provider key reaches the CLI.</summary>
internal static class CompleteExecutionModel
{
    public static void MapEndpoint(RouteGroupBuilder nodes) => nodes.MapPost("/node/execution/v1/{id:guid}/models",
        async (Guid id, HttpContext http, ICommandDispatcher commands, CancellationToken ct) =>
        {
            var body = await OperationHttp.ReadNodeBody(http.Request, NodeExecutionJson.Default.NodeExecutionModelRequest, ct, 131072);
            return body is null ? Results.BadRequest() : await OperationHttp.Run(async () =>
            {
                var response = await commands.Dispatch(new Command(OperationHttp.NodeId(http), id, body), ct);
                if (response.EndpointName is not null) http.Response.Headers[ModelGatewayHeaders.Endpoint] = response.EndpointName;
                if (response.AnsweredBy is not null) http.Response.Headers[ModelGatewayHeaders.AnsweredBy] = response.AnsweredBy;
                return Results.Content(response.Body, "application/json", statusCode: response.StatusCode);
            });
        });

    internal sealed record Command(Guid NodeId, Guid ExecutionId, NodeExecutionModelRequest Body) : ICommand<WorkChatCompletionResponse>;
    internal sealed class Handler(OperationDbContext db, OperatorNodeExecutionAccess access, IAgentAuthority authority,
        IWorkLeases leases, TimeProvider time, IWorkChatCompletion? models = null) : ICommandHandler<Command, WorkChatCompletionResponse>
    {
        public async Task<WorkChatCompletionResponse> Handle(Command command, CancellationToken ct)
        {
            var execution = await db.Executions.AsNoTracking()
                .SingleOrDefaultAsync(e => e.Id == command.ExecutionId && e.ExecutorNodeId == command.NodeId, ct)
                ?? throw new OperationException(OperationCodes.ExecutionNotFound);
            if (execution.Generation != command.Body.Generation || !await CurrentAsync(execution, ct)) return Stale();
            var body = command.Body.Request;
            if (body is null || body["model"] is not JsonValue model || !model.TryGetValue<string>(out var alias)
                || alias != NodeExecutionProtocol.ModelAlias || body["stream"] is not JsonValue stream
                || !stream.TryGetValue<bool>(out var streaming) || streaming || body["messages"] is not JsonArray { Count: > 0 and <= 64 }
                || body["tools"] is not null && body["tools"] is not JsonArray)
                return Refusal(400, "invalid_execution_model_request");
            if (body["tools"] is JsonArray tools && (tools.Count > 64
                || tools.Any(tool => tool is not JsonObject function || function["type"] is not JsonValue type
                    || !type.TryGetValue<string>(out var name) || name != "function")))
                return Refusal(400, "invalid_execution_model_request");
            if (models is null) return Refusal(503, "models_unavailable");
            var forwarded = (JsonObject)body.DeepClone();
            forwarded["model"] = execution.ModelName;
            forwarded["max_tokens"] = NodeExecutionProtocol.MaximumCompletionTokens;
            forwarded.Remove("max_completion_tokens");
            forwarded.Remove("stream_options");
            var result = await models.CompleteAsync(execution.RootWorkId, execution.RootGeneration, forwarded, ct);
            var after = await db.Executions.AsNoTracking().SingleAsync(e => e.Id == execution.Id, ct);
            return after.Generation == command.Body.Generation && await CurrentAsync(after, ct) ? result : Stale();
        }

        private async Task<bool> CurrentAsync(NodeExecution execution, CancellationToken ct) =>
            execution.ProfileId != RepositoryApplicationProtocol.Profile && !execution.StopRequested && execution.EffectiveState(time.GetUtcNow()) is ExecutionState.Starting or ExecutionState.Running
            && !string.IsNullOrWhiteSpace(execution.ModelName)
            && await ExecutionAuthority.IsCurrentAsync(execution, authority, leases, access, ct);

        private static WorkChatCompletionResponse Stale() => Refusal(409, "stale_execution");
        private static WorkChatCompletionResponse Refusal(int status, string code) => new(status,
            new JsonObject { ["error"] = new JsonObject { ["code"] = code } }.ToJsonString(), null, null);
    }
}
