using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Requests;

/// <summary>
/// A signed-in household member asks the agents something (UC-CHAT-ASK-ASSISTANT). The request is queued for the agents
/// host and answered later; this call returns 202 at once. Authorization stays here: only a member of a household.
/// </summary>
internal static class CreateAgentRequest
{
    public const int MaxTextLength = 4000;

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/agent-requests", async (NewAgentRequest body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            {
                var result = await dispatcher.Dispatch(new Command(body.Text), cancellationToken);
                return result.ToHttp(accepted => Results.Accepted($"/api/agent-requests/{accepted.Id}", accepted));
            })
            .RequireAuthorization()
            .WithTags("Agent requests")
            .Produces<AcceptedAgentRequest>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Command(string Text) : ICommand<CallResult<AcceptedAgentRequest>>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken) =>
            Task.FromResult(string.IsNullOrWhiteSpace(instance.Text)
                ? ValidationResult.Failure("agent_request.text_required")
                : instance.Text.Length > MaxTextLength
                    ? ValidationResult.Failure("agent_request.text_too_long")
                    : ValidationResult.Success());
    }

    internal sealed class Handler(
        ICurrentUser currentUser,
        IUserFamilyAccessReader households,
        WorkQueue queue,
        TimeProvider clock,
        IOptions<WorkQueueOptions> options) : ICommandHandler<Command, CallResult<AcceptedAgentRequest>>
    {
        public async Task<CallResult<AcceptedAgentRequest>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (currentUser.UserId is not { } member)
                return CallResult<AcceptedAgentRequest>.Failed(CallStatus.Unauthorized);
            if (await households.GetFamilyIdForUserAsync(member, cancellationToken) is not { } household)
                return CallResult<AcceptedAgentRequest>.Failed(CallStatus.Forbidden);

            var settings = options.Value;
            var id = await queue.EnqueueAsync(
                new EnqueueRequest(
                    AgentRequestPayload.Kind,
                    AgentRequestPayload.DefaultAgent,
                    AgentRequestPayload.Create(command.Text, member, household),
                    Guid.NewGuid().ToString("N"),
                    clock.GetUtcNow() + settings.RequestDeadline,
                    settings.RequestMaxAttempts),
                cancellationToken);
            return CallResult<AcceptedAgentRequest>.Ok(new AcceptedAgentRequest(id.Value, AgentRequestStatuses.Queued));
        }
    }
}

/// <summary>The 202 body: the id to poll and the status it starts in.</summary>
internal sealed record AcceptedAgentRequest(Guid Id, string Status);

/// <summary>The POST body of a household request.</summary>
internal sealed record NewAgentRequest(string Text);
