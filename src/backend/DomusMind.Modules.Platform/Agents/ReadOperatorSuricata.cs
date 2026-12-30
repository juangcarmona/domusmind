using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

using DomusMind.Modules.Platform.Requests;

namespace DomusMind.Modules.Platform.Agents;

internal static class ReadOperatorSuricata
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapGet("/api/operator-agents/suricata/requests/{id:guid}",
        async (Guid id, IQueryDispatcher queries, CancellationToken ct) =>
            (await queries.Dispatch(new Query(id), ct)).ToHttp(Results.Ok))
        .RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); })
        .Produces<OperatorQuestionView>().Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

    internal sealed record Query(Guid Id) : IQuery<CallResult<OperatorQuestionView>>;
    internal sealed class Handler(ICurrentUser user, OperatorNodeAdmission admission) : IQueryHandler<Query, CallResult<OperatorQuestionView>>
    {
        public async Task<CallResult<OperatorQuestionView>> Handle(Query query, CancellationToken ct)
        {
            var item = user.UserId is { } owner ? await admission.OwnedAsync(query.Id, owner, ct) : null;
            return item is null ? CallResult<OperatorQuestionView>.Failed(CallStatus.NotFound)
                : CallResult<OperatorQuestionView>.Ok(new(item.Id.Value, OperatorNodeAdmission.Read(item.Payload)!.Text,
                    item.CancelledAt is not null ? WorkStatus.Cancelled : item.Status,
                    item.Status == WorkStatus.Completed && item.CancelledAt is null ? AgentRequestPayload.AnswerOf(item.Outcome) : null,
                    item.OutcomeCode));
        }
    }
}
