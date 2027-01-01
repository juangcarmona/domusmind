using System.Security.Claims;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;
using DomusMind.Application.Abstractions.Calendar;
using DomusMind.Modules.Platform.Skills;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// Claims the oldest queued item for the agents host, waiting up to <c>wait</c> seconds when the queue is empty (long
/// poll, ADR-0018). The response carries the work token for this claim; 204 means nothing was queued in time.
/// </summary>
internal static class ClaimWork
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapPost("/work/claim", async (
                ClaimsPrincipal user, ClaimWorkRequest? body, int? wait, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            {
                var command = new Command(AgentCaller.From(user), body?.HostId, TimeSpan.FromSeconds(Math.Max(0, wait ?? 0)));
                var result = await dispatcher.Dispatch(command, cancellationToken);
                return result.Value is null ? Results.NoContent() : Results.Ok(result.Value);
            })
            .RequireAuthorization(AgentHostAuth.ClaimPolicy)
            .NeedsNoTool("Takes the next work item; no item is held yet.")
            .Produces<ClaimWorkResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Command(AgentCaller Caller, string? HostId, TimeSpan Wait) : ICommand<CallResult<ClaimWorkResponse?>>;

    internal sealed class Handler(WorkLongPoll longPoll, AgentTokens tokens, IAgentGrants grants, PlatformSettings settings, WorkQueue queue, IUserFamilyAccessReader households, TelegramPlanning? telegram = null, PersonalAgentWorkAdmission? personalAgents = null, OperatorNodeAdmission? operatorNodes = null, IEnumerable<IPrivateRequestContextFilter>? contextFilters = null, IHouseholdReader? members = null, TimeProvider? clock = null, AgentDocumentEvidence? evidence = null) : ICommandHandler<Command, CallResult<ClaimWorkResponse?>>
    {
        public async Task<CallResult<ClaimWorkResponse?>> Handle(Command command, CancellationToken cancellationToken)
        {
            var claimedBy = string.IsNullOrWhiteSpace(command.HostId) ? command.Caller.ClientId : $"{command.Caller.ClientId}/{command.HostId}";
            var lease = await longPoll.ClaimAsync(claimedBy, command.Wait, cancellationToken);
            if (lease is null) return CallResult<ClaimWorkResponse?>.Ok(null);

            if (lease.Kind is OperatorNodeWork.Kind or IsolatedNodeWork.Kind or RepositoryPreparationWork.Kind or RepositoryApplicationWork.Kind)
            {
                if (operatorNodes is null || !await operatorNodes.AuthorizedAsync(lease.Id.Value, lease.Generation, cancellationToken))
                {
                    await queue.FailAsync(lease.Id, lease.Generation, AgentOutcomeCodes.AgentsUnavailable, false, null, cancellationToken);
                    return CallResult<ClaimWorkResponse?>.Ok(null);
                }
                var operatorInput = JsonSerializer.Serialize(new { text = lease.Kind == RepositoryApplicationWork.Kind
                    ? "Apply the separately confirmed exact artifact." : OperatorNodeAdmission.Read(lease.PayloadJson)!.Text });
                var work = new WorkItemDto(lease.Id.Value, lease.Kind, lease.Agent, operatorInput,
                    lease.Generation, lease.Attempt, lease.MaxAttempts, lease.DeadlineAt);
                return CallResult<ClaimWorkResponse?>.Ok(new(work,
                    tokens.IssueWork(command.Caller.ClientId, lease.Id, lease.Generation), lease.LeaseExpiresAt,
                    [lease.Kind == RepositoryApplicationWork.Kind ? RepositoryApplicationWork.Tool
                        : lease.Kind == RepositoryPreparationWork.Kind ? RepositoryPreparationWork.Tool
                        : lease.Kind == IsolatedNodeWork.Kind ? IsolatedNodeWork.Tool : OperatorNodeWork.ReadTool]));
            }

            if (lease.Kind == PersonalAgentWork.Kind)
            {
                var personalInput = personalAgents is null ? null : await personalAgents.InputAsync(lease, cancellationToken);
                if (personalInput is null)
                {
                    await queue.FailAsync(lease.Id, lease.Generation, AgentOutcomeCodes.AgentsUnavailable, false, null, cancellationToken);
                    return CallResult<ClaimWorkResponse?>.Ok(null);
                }

                var work = new WorkItemDto(lease.Id.Value, lease.Kind, lease.Agent, JsonSerializer.Serialize(personalInput.Input),
                    lease.Generation, lease.Attempt, lease.MaxAttempts, lease.DeadlineAt);
                return CallResult<ClaimWorkResponse?>.Ok(new ClaimWorkResponse(work,
                    tokens.IssueWork(command.Caller.ClientId, lease.Id, lease.Generation), lease.LeaseExpiresAt, personalInput.Tools));
            }

            var agent = AgentCatalogue.Find(lease.Agent);
            RequestGrant? grant = null;
            if (lease.Kind == AgentRequestPayload.Kind)
            {
                if (agent is null || AgentRequestPayload.RequestedBy(lease.PayloadJson) is not { } member
                    || await grants.GrantForAsync(lease.RootId, member, cancellationToken) is not { } currentGrant)
                    return CallResult<ClaimWorkResponse?>.Ok(null);

                if (!AgentRequestPayload.IsSkillImprovement(lease.PayloadJson) && AgentCatalogue.RequiresAdultChat(agent.Name)
                    && !agent.Tools.All(currentGrant.Tools.Contains))
                    return CallResult<ClaimWorkResponse?>.Ok(null);

                grant = currentGrant;
            }

            var allowedTools = grant is null || agent is null ? [] : RequestGrants.ToolsFor(agent,
                AgentRequestPayload.IsSkillImprovement(lease.PayloadJson)).Where(grant.Tools.Contains).ToArray();
            if (lease.Id.Value != lease.RootId)
                allowedTools = allowedTools.Where(tool => tool is not (ToolNames.AddShopping or TelegramToolNames.OfferPlan)).ToArray();
            if (lease.Kind == TelegramPlanningWork.Kind && telegram is not null)
                allowedTools = await telegram.FactToolsAsync(lease.PayloadJson, lease.Agent, cancellationToken);
            var allowedDelegates = grant is not null && agent is not null && allowedTools.Contains(ToolNames.AskSpecialist)
                ? agent.Delegates.Where(target => AgentCatalogue.MayDelegate(agent, target, grant)).ToArray()
                : lease.Kind == TelegramPlanningWork.Kind && telegram is not null
                    ? await telegram.DelegatesAsync(lease.PayloadJson, cancellationToken) : [];

            // Skill work carries the operator's switch as it is at this claim; native conversation history is scoped before sending any earlier questions to the host.
            var input = lease.Kind switch
            {
                TelegramPlanningWork.Kind when telegram is not null => await telegram.InputForAsync(lease.PayloadJson, cancellationToken),
                _ when SkillWorkKinds.Is(lease.Kind) =>
                    SkillWorkPayload.InputFor(lease.PayloadJson, await settings.AutoActivationAsync(cancellationToken)),
                AgentRequestPayload.Kind => await ConversationInputAsync(lease, allowedTools.Contains(TelegramToolNames.OfferPlan), cancellationToken),
                _ => AgentRequestPayload.InputFor(lease.PayloadJson),
            };
            var item = new WorkItemDto(
                lease.Id.Value, lease.Kind, lease.Agent, input,
                lease.Generation, lease.Attempt, lease.MaxAttempts, lease.DeadlineAt);
            return CallResult<ClaimWorkResponse?>.Ok(new ClaimWorkResponse(
                item, tokens.IssueWork(command.Caller.ClientId, lease.Id, lease.Generation), lease.LeaseExpiresAt,
                allowedTools,
                (lease.Kind == SkillWorkKinds.Proposal ||
                    lease.Kind == SkillWorkKinds.Decision && SkillWorkPayload.Read(lease.PayloadJson).Action == SkillActions.Check) &&
                AgentCatalogue.Find(lease.Agent) is { } evaluated
                    ? RequestGrants.ToolsFor(evaluated, improvement: false)
                    : null,
                allowedDelegates));
        }

        private async Task<string> ConversationInputAsync(WorkLease lease, bool canPlan, CancellationToken ct)
        {
            if (lease.Id.Value != lease.RootId || AgentRequestPayload.ConversationIdOf(lease.PayloadJson) is not { } conversation
                || AgentRequestPayload.RequestedBy(lease.PayloadJson) is not { } owner
                || AgentRequestPayload.FamilyIdOf(lease.PayloadJson) is not { } household)
                return AgentRequestPayload.InputFor(lease.PayloadJson);
            if (await households.GetFamilyIdForUserAsync(owner, ct) != household)
                return """{"text":""}""";

            var earlierQuestions = await queue.ReadEarlierQuestionsAsync(household, owner, conversation, lease.Id, ct);
            if (contextFilters is not null)
                earlierQuestions = earlierQuestions.Where(question => !contextFilters.Any(filter => filter.ExcludeEarlierQuestion(question))).ToArray();
            if (canPlan && members is not null && clock is not null)
            {
                var today = await FamilyPlanPlanning.HouseholdDateAsync(members, household, clock.GetUtcNow().UtcDateTime, ct);
                var pending = await queue.PendingPlanAsync(household, owner, conversation, null, ct);
                if (pending is not null && pending.DocumentDerived &&
                    (evidence is null || !await evidence.IsCurrentAsync(pending, owner, ct)))
                    pending = null;
                var offer = ChatPlans.ReceiptOf(pending?.Outcome);
                var pendingPlan = offer?.Expires > clock.GetUtcNow() ? new { reference = pending!.Id.Value, offer.Answer } : null;
                return JsonSerializer.Serialize(new { text = AgentRequestPayload.TextOf(lease.PayloadJson), earlierQuestions, today, pendingPlan });
            }
            if (earlierQuestions.Length == 0) return AgentRequestPayload.InputFor(lease.PayloadJson);
            return JsonSerializer.Serialize(new { text = AgentRequestPayload.TextOf(lease.PayloadJson), earlierQuestions });
        }
    }
}
