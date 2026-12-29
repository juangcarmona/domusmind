using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Skills;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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
    public const int MaxIdempotencyKeyLength = 100;

    /// <summary>Optional. A repeat with the same key from the same member returns the first request instead of queuing another (ADR-0018 decision 5).</summary>
    public const string IdempotencyKeyHeader = "Idempotency-Key";

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/agent-requests", async (
                NewAgentRequest body, [FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            {
                var result = await dispatcher.Dispatch(new Command(body.Text, idempotencyKey, body.Agent, body.SkillImprovement, body.ConversationId, body.ChildDisclosureRevision), cancellationToken);
                return result.ToHttp(accepted => Results.Accepted($"/api/agent-requests/{accepted.Id}", accepted));
            })
            .RequireAuthorization()
            .WithTags("Agent requests")
            .Produces<AcceptedAgentRequest>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(string Text, string? IdempotencyKey = null, string? Agent = null, bool SkillImprovement = false, Guid? ConversationId = null, string? ChildDisclosureRevision = null) : ICommand<CallResult<AcceptedAgentRequest>>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken) =>
            Task.FromResult(string.IsNullOrWhiteSpace(instance.Text)
                ? ValidationResult.Failure("agent_request.text_required")
                : instance.Text.Length > MaxTextLength
                    ? ValidationResult.Failure("agent_request.text_too_long")
                    : instance.IdempotencyKey is { Length: > MaxIdempotencyKeyLength }
                        ? ValidationResult.Failure("agent_request.idempotency_key_too_long")
                        : instance.Agent is { } agent && AgentCatalogue.Find(agent) is null
                            ? ValidationResult.Failure("agent_request.unknown_agent")
                            : ValidationResult.Success());
    }

    internal sealed class Handler(
        ICurrentUser currentUser,
        IUserFamilyAccessReader households,
        IPlatformOperators operators,
        IHouseholdReader members,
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

            if (command.SkillImprovement && !operators.IsOperator(member))
                return CallResult<AcceptedAgentRequest>.Failed(CallStatus.Forbidden);

            var conversation = command.ConversationId;
            if (conversation == Guid.Empty || command.SkillImprovement && conversation is not null)
                return CallResult<AcceptedAgentRequest>.Failed(CallStatus.Invalid);

            var childConversation = false;
            var homeSetupManager = false;
            var agent = command.Agent ?? AgentRequestPayload.DefaultAgent;
            if (!command.SkillImprovement)
            {
                var linked = await members.FindMemberByAccountAsync(household, member, cancellationToken);
                if (linked is not { Role: "Adult" or "Child" })
                    return CallResult<AcceptedAgentRequest>.Failed(CallStatus.Forbidden);

                childConversation = linked.Role == "Child";
                homeSetupManager = !childConversation && linked.IsManager && agent is AgentCatalogue.Owl or AgentCatalogue.Gecko;
                if (childConversation && AgentCatalogue.RequiresAdultChat(command.Agent))
                    return CallResult<AcceptedAgentRequest>.Failed(CallStatus.Forbidden);
                if (childConversation)
                {
                    var disclosure = ChildChatDisclosure.For((await members.GetSettingsAsync(household, cancellationToken))?.PrimaryLanguageCode);
                    if (!string.Equals(command.ChildDisclosureRevision, disclosure.Revision, StringComparison.Ordinal))
                        return CallResult<AcceptedAgentRequest>.Failed(CallStatus.Conflict);
                }

                // Preserve the audience of the original conversation if the member's role changes later.
                if (conversation is { } existing && !await queue.HasConversationAsync(household, member, existing, cancellationToken, childConversation))
                    return CallResult<AcceptedAgentRequest>.Failed(CallStatus.NotFound);
                conversation ??= Guid.NewGuid();
            }

            var settings = options.Value;
            var id = await queue.EnqueueFamilyRequestAsync(household,
                new EnqueueRequest(
                    AgentRequestPayload.Kind,
                    agent,
                    AgentRequestPayload.Create(command.Text, member, household, command.SkillImprovement, conversation, childConversation, homeSetupManager),
                    IdempotencyKeyFor(member, command.IdempotencyKey),
                    clock.GetUtcNow() + settings.RequestDeadline,
                    settings.RequestMaxAttempts,
                    Routing: command.SkillImprovement || conversation is not null ? WorkRouting.LocalOnly : ModelRouting.Decide(agent)),
                cancellationToken);
            if (id is not { } item)
                return CallResult<AcceptedAgentRequest>.Failed(CallStatus.Conflict);

            // An idempotent retry may arrive with a different default conversation ID.
            var stored = await queue.GetAsync(item, cancellationToken);
            if (stored is null || AgentRequestPayload.FamilyIdOf(stored.Payload) != household)
                return CallResult<AcceptedAgentRequest>.Failed(CallStatus.Conflict);
            return CallResult<AcceptedAgentRequest>.Ok(new AcceptedAgentRequest(item.Value, AgentRequestStatuses.Queued,
                AgentRequestPayload.ConversationIdOf(stored.Payload)));
        }

        /// <summary>A client key is scoped to the member, so two members using the same key never meet. Without one, every call is new.</summary>
        private static string IdempotencyKeyFor(Guid member, string? clientKey) =>
            string.IsNullOrWhiteSpace(clientKey) ? Guid.NewGuid().ToString("N") : $"agent-request:{member:N}:{clientKey.Trim()}";
    }
}

/// <summary>The 202 body: the id to poll and the status it starts in.</summary>
internal sealed record AcceptedAgentRequest(Guid Id, string Status, Guid? ConversationId = null);

/// <summary>The POST body of a household request.</summary>
internal sealed record NewAgentRequest(string Text, string? Agent = null, bool SkillImprovement = false, Guid? ConversationId = null, string? ChildDisclosureRevision = null);
