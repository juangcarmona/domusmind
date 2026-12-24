using System.Security.Claims;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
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
    public const int MaxAnswerLength = 20000;

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/agent/work/{id:guid}/complete", async (
                Guid id, ClaimsPrincipal user, CompleteWorkRequest body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(AgentCaller.From(user), id, body.Answer, body.AnsweredBy), cancellationToken))
                    .ToHttp(_ => Results.Ok()))
            .RequireAuthorization(AgentHostAuth.WorkPolicy)
            .WithTags("Agent host")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(AgentCaller Caller, Guid ItemId, string Answer, AnsweredBy? AnsweredBy) : ICommand<CallResult<bool>>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(instance.Answer)) errors.Add("work.answer_required");
            else if (instance.Answer.Length > MaxAnswerLength) errors.Add("work.answer_too_long");
            if (instance.AnsweredBy is { } by
                && (string.IsNullOrWhiteSpace(by.Endpoint) || by.Kind is not (AnsweredByKinds.Stub or AnsweredByKinds.Real)))
                errors.Add("work.answered_by_invalid");
            return Task.FromResult(errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]));
        }
    }

    internal sealed class Handler(WorkQueue queue) : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            var check = await WorkCall.CheckAsync(queue, command.Caller, command.ItemId, cancellationToken);
            if (check.Refusal is { } refusal) return CallResult<bool>.Failed(refusal);

            var outcome = AgentRequestPayload.Outcome(command.Answer, command.AnsweredBy?.Endpoint, command.AnsweredBy?.Kind);
            var result = await queue.CompleteAsync(new WorkItemId(command.ItemId), check.Generation, outcome, cancellationToken);
            return result == LeaseResult.Stale ? CallResult<bool>.Failed(CallStatus.Conflict) : CallResult<bool>.Ok(true);
        }
    }
}
