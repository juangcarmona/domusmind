using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Skills;

internal static class GetSkillProposalStatus
{
    private static readonly string[] Outcomes =
    [
        SkillWorkOutcomes.Waiting, SkillWorkOutcomes.Activated, SkillWorkOutcomes.Rejected, SkillWorkOutcomes.Unverified,
        SkillWorkOutcomes.Applied, SkillWorkOutcomes.Checked, SkillWorkOutcomes.RolledBack, SkillWorkOutcomes.RollbackPreview,
    ];

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/platform/skill-proposals/{id:guid}", async (Guid id, HttpContext http, IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return (await dispatcher.Dispatch(new Query(id), ct)).ToHttp(Results.Ok);
            })
            .RequireAuthorization().WithTags("Platform skills")
            .Produces<ProposalStatus>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status403Forbidden).Produces(StatusCodes.Status404NotFound);

    internal sealed record Query(Guid Id) : IQuery<CallResult<ProposalStatus>>;
    internal sealed record ProposalStatus(Guid Id, string Status, string? Outcome, string? FailureCode, SkillRollbackPoint? Rollback);

    internal sealed class Handler(ICurrentUser currentUser, IPlatformOperators operators, WorkQueue queue)
        : IQueryHandler<Query, CallResult<ProposalStatus>>
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public async Task<CallResult<ProposalStatus>> Handle(Query query, CancellationToken cancellationToken)
        {
            if (currentUser.UserId is not { } user) return CallResult<ProposalStatus>.Failed(CallStatus.Unauthorized);
            if (!operators.IsOperator(user)) return CallResult<ProposalStatus>.Failed(CallStatus.Forbidden);

            var item = await queue.GetAsync(new WorkItemId(query.Id), cancellationToken);
            if (item is null || !SkillWorkKinds.Is(item.Kind)) return CallResult<ProposalStatus>.Failed(CallStatus.NotFound);

            var answer = AgentRequestPayload.AnswerOf(item.Outcome);
            SkillRollbackPoint? rollback = null;
            if (answer == SkillWorkOutcomes.RollbackPreview && item.Kind == SkillWorkKinds.Decision &&
                SkillWorkPayload.Read(item.Payload).Action == SkillActions.PreviewRollback)
            {
                using var result = JsonDocument.Parse(item.Outcome!);
                rollback = result.RootElement.GetProperty("skillRollback").Deserialize<SkillRollbackPoint>(Json);
            }
            return CallResult<ProposalStatus>.Ok(new ProposalStatus(query.Id, item.Status,
                Outcomes.Contains(answer, StringComparer.Ordinal) ? answer : null, item.OutcomeCode, rollback));
        }
    }
}
