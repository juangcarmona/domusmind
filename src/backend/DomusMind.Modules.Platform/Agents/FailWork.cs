using System.Security.Claims;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// Reports that the current claim could not be answered. The code must be one of <see cref="AgentOutcomeCodes"/>. A
/// retryable failure returns the item to the queue while attempts and time remain; otherwise it is final and the member
/// sees the code.
/// </summary>
internal static class FailWork
{
    private static readonly string[] Codes =
        [AgentOutcomeCodes.ModelUnavailable, AgentOutcomeCodes.LeaseLost, AgentOutcomeCodes.AgentsUnavailable, AgentOutcomeCodes.NoAllowedEndpoint];

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapPost("/fail", async (
                Guid id, HttpContext http, FailWorkRequest body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(http.AgentPrincipal(), body.Code, body.Retryable), cancellationToken))
                    .ToHttp(_ => Results.Ok()))
            .NeedsNoTool("Ends the claimed item with a failure.")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(AgentPrincipal Principal, string Code, bool Retryable) : ICommand<CallResult<bool>>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken) =>
            Task.FromResult(Codes.Contains(instance.Code) ? ValidationResult.Success() : ValidationResult.Failure("work.outcome_code_unknown"));
    }

    internal sealed class Handler(WorkQueue queue, TelegramPlanning? telegram = null) : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            var result = await queue.FailAsync(new WorkItemId(command.Principal.ItemId), command.Principal.Generation, command.Code, command.Retryable, null, cancellationToken);
            if (result == LeaseResult.Applied && telegram is not null && command.Principal.Kind == TelegramPlanningWork.Kind)
                await telegram.NotifyFailedAsync(command.Principal.ItemId, cancellationToken);
            return result == LeaseResult.Stale ? CallResult<bool>.Failed(CallStatus.Conflict) : CallResult<bool>.Ok(true);
        }
    }
}
