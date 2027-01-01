using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Requests;

/// <summary>
/// Returns a request to the member who made it. Any other member, and an unknown id, get the same 404: the existence of
/// another member's request is not disclosed.
/// </summary>
internal static class GetAgentRequest
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/agent-requests/{id:guid}", async (Guid id, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(id), cancellationToken)).ToHttp(Results.Ok))
            .RequireAuthorization()
            .WithTags("Agent requests")
            .Produces<AgentRequestResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);

    internal sealed record Query(Guid Id) : IQuery<CallResult<AgentRequestResponse>>;

    internal sealed class Handler(ICurrentUser currentUser, IUserFamilyAccessReader households, WorkQueue queue, AgentDocumentEvidence evidence) : IQueryHandler<Query, CallResult<AgentRequestResponse>>
    {
        public async Task<CallResult<AgentRequestResponse>> Handle(Query query, CancellationToken cancellationToken)
        {
            if (currentUser.UserId is not { } member)
                return CallResult<AgentRequestResponse>.Failed(CallStatus.Unauthorized);

            var item = await queue.GetAsync(new WorkItemId(query.Id), cancellationToken);
            if (item is null || item.Depth != 0 || item.Kind != AgentRequestPayload.Kind || AgentRequestPayload.RequestedBy(item.Payload) != member)
                return CallResult<AgentRequestResponse>.Failed(CallStatus.NotFound);

            if (await households.GetFamilyIdForUserAsync(member, cancellationToken) is not { } household
                || AgentRequestPayload.FamilyIdOf(item.Payload) != household)
                return CallResult<AgentRequestResponse>.Failed(CallStatus.NotFound);

            var parts = await queue.ContributionsAsync(item.Id.Value, cancellationToken);
            var answer = ToResponse(item, [.. parts.Select(p => new AgentContribution(p.Agent, p.Part, p.Status))]);
            if ((answer.Answer is not null || answer.Shopping is not null) && !await evidence.CanDiscloseAsync(item, member, cancellationToken))
                answer = AgentDocumentEvidence.Withhold(answer);
            return CallResult<AgentRequestResponse>.Ok(answer);
        }
    }

    internal static AgentRequestResponse ToResponse(WorkItem item, IReadOnlyList<AgentContribution> contributions)
    {
        string? answer = null;
        AnsweredBy? answeredBy = null;
        if (item.Outcome is not null)
        {
            using var outcome = JsonDocument.Parse(item.Outcome);
            var root = outcome.RootElement;
            if (root.TryGetProperty("answer", out var text) && text.ValueKind == JsonValueKind.String)
                answer = text.GetString();
            if (root.TryGetProperty("answeredBy", out var by) && by.ValueKind == JsonValueKind.Object)
                answeredBy = new AnsweredBy(by.GetProperty("endpoint").GetString()!, by.GetProperty("kind").GetString()!);
        }

        var status = item.CancelledAt is null ? item.Status : AgentRequestStatuses.Cancelled;
        return new AgentRequestResponse(item.Id.Value, status, item.OutcomeCode, answer, answeredBy, contributions, item.Agent,
            item.DocumentDerived, ChatActions.ReceiptOf(item.Outcome)?.View, ChatPlans.ReceiptOf(item.Outcome)?.View);
    }
}

/// <summary>What a member sees of a request: its state, the outcome code of a failure, and the answer with who gave it.</summary>
internal sealed record AgentRequestResponse(Guid Id, string Status, string? OutcomeCode, string? Answer, AnsweredBy? AnsweredBy, IReadOnlyList<AgentContribution> Contributions, string Agent, bool DocumentsConsulted, ShoppingView? Shopping = null, PlanView? Plan = null);
