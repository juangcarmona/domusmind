using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// Owl reads the outcome of a part it delegated, by the key it used. The answer is returned only when the part completed and
/// the request is still live: a cancelled request shows nothing (BR-AGENT-WORK-IS-GRANTED).
/// </summary>
internal static class ReadChildResult
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapGet("/delegations/{key}", async (
                Guid id, string key, HttpContext http, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(http.AgentPrincipal(), key), cancellationToken)).ToHttp(Results.Ok))
            .RequireTool(ToolNames.ReadSpecialistResult)
            .Produces<ChildResultResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status422UnprocessableEntity)
            .Produces(StatusCodes.Status429TooManyRequests);

    internal sealed record Query(AgentPrincipal Principal, string Key) : IQuery<CallResult<ChildResultResponse>>;

    internal sealed class Handler(WorkQueue queue, AgentDocumentEvidence evidence, TelegramPlanning? telegram = null) : IQueryHandler<Query, CallResult<ChildResultResponse>>
    {
        public async Task<CallResult<ChildResultResponse>> Handle(Query query, CancellationToken cancellationToken)
        {
            var principal = query.Principal;
            if (principal.ItemId != principal.RootId)
                return CallResult<ChildResultResponse>.Failed(CallStatus.Forbidden);

            // The request must still be live when the part is read: a cancelled request shows no part, finished or not.
            var rootId = new WorkItemId(principal.RootId);
            if (await queue.GetAsync(rootId, cancellationToken) is not { CancelledAt: null, Status: WorkStatus.Queued or WorkStatus.Claimed } root)
                return CallResult<ChildResultResponse>.Failed(CallStatus.Conflict);

            if (principal.Kind == TelegramPlanningWork.Kind && (telegram is null || !telegram.TrySpend(root.Payload)))
                return CallResult<ChildResultResponse>.Failed(CallStatus.Exhausted);

            var parts = await queue.ContributionsAsync(principal.RootId, cancellationToken);
            if (parts.FirstOrDefault(p => string.Equals(p.Key, query.Key, StringComparison.Ordinal)) is not { } part)
                return CallResult<ChildResultResponse>.Failed(CallStatus.Unprocessable);

            var answer = part.Status != ContributionStatuses.Completed ? null
                : principal.Kind == TelegramPlanningWork.Kind && telegram is not null
                    ? await telegram.ChildAnswerAsync(part.ChildId, cancellationToken)
                    : AgentRequestPayload.AnswerOf(part.Outcome);
            if (answer is not null &&
                (await queue.GetAsync(rootId, cancellationToken) is not { CancelledAt: null, Status: WorkStatus.Queued or WorkStatus.Claimed } current
                    || !await evidence.IsCurrentAsync(current, principal.MemberId, cancellationToken)))
                return CallResult<ChildResultResponse>.Failed(CallStatus.Conflict);
            return CallResult<ChildResultResponse>.Ok(new ChildResultResponse(part.Key, part.Agent, part.Part, part.Status, answer));
        }
    }
}
