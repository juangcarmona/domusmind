using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json.Nodes;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.ModelGateway.Persistence;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.ModelGateway;

/// <summary>
/// The OpenAI-compatible chat completion the agents host calls (ADR-0028 decision 1). Only a work token reaches it. The core
/// chooses the endpoint, calls it within a bound and records which endpoint answered, never the content.
/// </summary>
internal static class ChatCompletion
{
    public const string Path = "/v1/chat/completions";

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost(Path, async (
                JsonObject body, ClaimsPrincipal user, HttpContext http, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(AgentWorkAccess.SubjectOf(user), body), cancellationToken)).ToHttp(http.Response))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Model gateway")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status429TooManyRequests)
            .Produces(StatusCodes.Status502BadGateway)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .Produces(StatusCodes.Status504GatewayTimeout);

    internal sealed record Command(WorkTokenSubject? Subject, JsonObject Body) : ICommand<GatewayResult>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
        {
            var errors = new List<string>();
            if (instance.Body["model"] is not JsonValue { } model || !model.TryGetValue<string>(out var name) || string.IsNullOrWhiteSpace(name))
                errors.Add("chat.model_required");
            if (instance.Body["messages"] is not JsonArray { Count: > 0 })
                errors.Add("chat.messages_required");
            if (instance.Body["stream"] is JsonValue stream && stream.TryGetValue<bool>(out var streaming) && streaming)
                errors.Add("chat.stream_not_supported");
            return Task.FromResult(errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]));
        }
    }

    internal sealed class Handler(
        IWorkLeases leases,
        IWorkModelCalls calls,
        EndpointSelection selection,
        UpstreamModelClient upstream,
        ModelGatewayDbContext db,
        TimeProvider clock) : ICommandHandler<Command, GatewayResult>
    {
        public async Task<GatewayResult> Handle(Command command, CancellationToken cancellationToken)
        {
            if (command.Subject is not { } subject) return GatewayResult.Refusal(StatusCodes.Status403Forbidden, "forbidden", "The token names no work item.");
            if (!await leases.IsCurrentAsync(subject.ItemId, subject.Generation, cancellationToken)) return GatewayResult.StaleLease();

            var model = command.Body["model"]!.GetValue<string>();
            var started = Stopwatch.GetTimestamp();

            // The routing was decided when the request was created and is read from the root, never from the host. An
            // unreadable routing is a stale claim, so no model is called.
            if (await calls.RoutingOfAsync(subject.ItemId, subject.Generation, cancellationToken) is not { } routing) return GatewayResult.StaleLease();
            if (selection.Select(model, routing) is not { } endpoint)
            {
                await RecordAsync(subject, null, model, ModelCallStatuses.NoAllowedEndpoint, null, started, cancellationToken);
                return GatewayResult.NoAllowedEndpoint();
            }

            // One conditional UPDATE admits the call or refuses it before any model is reached. No endpoint means no charge.
            if (!await calls.TryChargeCallAsync(subject.ItemId, subject.Generation, cancellationToken))
            {
                await RecordAsync(subject, null, model, ModelCallStatuses.BudgetExhausted, null, started, cancellationToken);
                return GatewayResult.BudgetExhausted();
            }

            var result = await upstream.CompleteAsync(endpoint, command.Body, cancellationToken);
            await calls.RecordTokensAsync(subject.ItemId, (result.PromptTokens ?? 0) + (result.CompletionTokens ?? 0), CancellationToken.None);
            var answered = result.Outcome == UpstreamOutcome.Answered;
            var status = answered ? ModelCallStatuses.Ok : ModelCallStatuses.ModelUnavailable;
            await RecordAsync(subject, endpoint, model, status, result, started, cancellationToken);

            // The upstream call may have finished after the requester revoked its lease.
            if (!await leases.IsCurrentAsync(subject.ItemId, subject.Generation, cancellationToken))
                return GatewayResult.StaleLease();
            if (answered) return GatewayResult.Answer(result.Body!, endpoint);

            return result.Outcome == UpstreamOutcome.TimedOut
                ? GatewayResult.Unavailable(StatusCodes.Status504GatewayTimeout, "The model endpoint did not answer in time.")
                : GatewayResult.Unavailable(StatusCodes.Status502BadGateway, "The model endpoint refused or failed the call.");
        }

        private async Task RecordAsync(
            WorkTokenSubject subject, ModelEndpointOptions? endpoint, string model, string status,
            UpstreamResult? result, long started, CancellationToken cancellationToken)
        {
            db.ModelCalls.Add(new ModelCall
            {
                Id = Guid.NewGuid(),
                ItemId = subject.ItemId,
                Generation = subject.Generation,
                EndpointName = endpoint?.Name,
                EndpointKind = endpoint?.Kind.ToString(),
                IsStub = endpoint?.IsStub ?? false,
                Model = model.Length > 200 ? model[..200] : model,
                Status = status,
                UpstreamStatus = result?.StatusCode,
                DurationMs = (int)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                PromptTokens = result?.PromptTokens,
                CompletionTokens = result?.CompletionTokens,
                CreatedAt = clock.GetUtcNow(),
            });
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
