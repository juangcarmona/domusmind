using System.Text.RegularExpressions;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// Owl hands one part of an admitted request to a specialist (FR-AGENT-COLLABORATION). The part is a child of the same work
/// item: it shares the budget, the requester and the routing, and the same key creates it once. Depth is one: a specialist
/// cannot delegate. The question is the child's input; it is not stored anywhere else.
/// </summary>
internal static partial class DelegateWork
{
    public const int MaxQuestionLength = Requests.CreateAgentRequest.MaxTextLength;
    public const int MaxKeyLength = 100;

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapPost("/delegate", async (
                Guid id, HttpContext http, DelegateWorkRequest body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(http.AgentPrincipal(), body.Agent, body.Question, body.Key, body.Part), cancellationToken))
                    .ToHttp(Results.Ok))
            .RequireTool(ToolNames.AskSpecialist)
            .Produces<DelegatedWorkResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status429TooManyRequests);

    internal sealed record Command(AgentPrincipal Principal, string Agent, string Question, string Key, string? Part)
        : ICommand<CallResult<DelegatedWorkResponse>>;

    internal sealed partial class Validator : IValidator<Command>
    {
        [GeneratedRegex("^[a-z0-9][a-z0-9 _-]*$")]
        private static partial Regex PartPattern();

        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(instance.Agent)) errors.Add("delegation.agent_required");
            if (string.IsNullOrWhiteSpace(instance.Question)) errors.Add("delegation.question_required");
            else if (instance.Question.Length > MaxQuestionLength) errors.Add("delegation.question_too_long");
            if (string.IsNullOrWhiteSpace(instance.Key)) errors.Add("delegation.key_required");
            else if (instance.Key.Length > MaxKeyLength) errors.Add("delegation.key_too_long");
            if (instance.Part is { } part && (part.Length is 0 or > AgentLabels.MaxPartLength || !PartPattern().IsMatch(part)))
                errors.Add("delegation.part_invalid");
            return Task.FromResult(errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]));
        }
    }

    internal sealed class Handler(WorkQueue queue, TelegramPlanning? telegram = null) : ICommandHandler<Command, CallResult<DelegatedWorkResponse>>
    {
        public async Task<CallResult<DelegatedWorkResponse>> Handle(Command command, CancellationToken cancellationToken)
        {
            var principal = command.Principal;
            if (await queue.GetAsync(new WorkItemId(principal.ItemId), cancellationToken) is not { } parent)
                return CallResult<DelegatedWorkResponse>.Failed(CallStatus.NotFound);

            if (parent.Kind == TelegramPlanningWork.Kind && telegram is not null)
                return await telegram.DelegateAsync(principal, parent.Payload, command.Agent, command.Question, command.Key, command.Part, cancellationToken);

            // Depth is one: only the request itself delegates, and only to an agent its catalogue entry names. An unknown
            // agent and a forbidden one answer alike.
            if (parent.ParentId is not null || parent.Depth != 0
                || AgentCatalogue.Find(principal.Agent) is not { } self || !AgentCatalogue.MayDelegate(self, command.Agent, principal.Grant)
                || AgentRequestPayload.FamilyIdOf(parent.Payload) is not { } household)
                return CallResult<DelegatedWorkResponse>.Failed(CallStatus.Forbidden);

            var partLabel = command.Agent switch
            {
                AgentCatalogue.Elephant => "agenda",
                AgentCatalogue.Squirrel => "shopping",
                AgentCatalogue.Gecko => "home",
                _ => command.Part,
            };
            var result = await queue.DelegateAsync(
                new DelegationRequest(
                    principal.RootId, principal.ItemId, command.Agent,
                    AgentRequestPayload.Create(command.Question, principal.MemberId, household), command.Key, partLabel),
                cancellationToken);
            switch (result.Outcome)
            {
                case DelegationOutcome.RootNotLive:
                    return CallResult<DelegatedWorkResponse>.Failed(CallStatus.Conflict);
                case DelegationOutcome.AgentUnavailable:
                    return CallResult<DelegatedWorkResponse>.Failed(CallStatus.Forbidden);
                case DelegationOutcome.BudgetExhausted:
                    return CallResult<DelegatedWorkResponse>.Failed(CallStatus.Exhausted);
            }

            var parts = await queue.ContributionsAsync(principal.RootId, cancellationToken);
            return parts.FirstOrDefault(p => p.ChildId == result.ChildId) is { } part
                ? CallResult<DelegatedWorkResponse>.Ok(new DelegatedWorkResponse(command.Key, part.Agent, part.Part, part.Status))
                : CallResult<DelegatedWorkResponse>.Failed(CallStatus.Conflict);
        }
    }
}
