using System.Security.Claims;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.ModelGateway.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Records the answer of the current claim. Repeating the call for the same generation changes nothing and is a 200.</summary>
internal static class CompleteWork
{
    public const int MaxAnswerLength = AgentLimits.MaxAnswerLength;

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapPost("/complete", async (
                Guid id, HttpContext http, CompleteWorkRequest body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(http.AgentPrincipal(), body.Answer), cancellationToken))
                    .ToHttp(_ => Results.Ok()))
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(AgentPrincipal Principal, string Answer) : ICommand<CallResult<bool>>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(instance.Answer)) errors.Add("work.answer_required");
            else if (instance.Answer.Length > MaxAnswerLength) errors.Add("work.answer_too_long");
            return Task.FromResult(errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]));
        }
    }

    internal sealed class Handler(WorkQueue queue, IModelAnswers modelAnswers, TelegramPlanning? telegram = null) : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            var itemId = command.Principal.ItemId;
            var generation = command.Principal.Generation;
            if (command.Principal.Kind == TelegramPlanningWork.Kind)
            {
                if (telegram is null) return CallResult<bool>.Failed(CallStatus.Conflict);
                await telegram.CompleteAsync(new WorkItemId(itemId), generation, command.Answer, cancellationToken);
                return CallResult<bool>.Ok(true);
            }
            // Who answered is what the core recorded for the model calls of this claim, never what the host says (ADR-0022 decision 3).
            var origin = await modelAnswers.LastAnswerAsync(itemId, generation, cancellationToken);
            var outcome = AgentRequestPayload.Outcome(
                command.Answer, origin?.Endpoint, origin is null ? null : origin.IsStub ? AnsweredByKinds.Stub : AnsweredByKinds.Real);
            var result = await queue.CompleteAsync(new WorkItemId(itemId), generation, outcome, cancellationToken);
            return result == LeaseResult.Stale ? CallResult<bool>.Failed(CallStatus.Conflict) : CallResult<bool>.Ok(true);
        }
    }
}
