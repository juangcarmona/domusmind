using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

internal static class ReadIsolatedSuricata
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapGet("/api/operator-agents/suricata/isolated/requests/{id:guid}",
        async (Guid id, IQueryDispatcher queries, CancellationToken ct) =>
            (await queries.Dispatch(new Query(id), ct)).ToHttp(Results.Ok))
        .RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); })
        .Produces<OperatorIsolatedQuestionView>().Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

    internal sealed record Query(Guid Id) : IQuery<CallResult<OperatorIsolatedQuestionView>>;
    internal sealed class Handler(ICurrentUser user, OperatorNodeAdmission admission, TimeProvider clock,
        IOperatorNodeExecutionAccess? executions = null) : IQueryHandler<Query, CallResult<OperatorIsolatedQuestionView>>
    {
        public async Task<CallResult<OperatorIsolatedQuestionView>> Handle(Query query, CancellationToken ct)
        {
            var item = user.UserId is { } owner ? await admission.OwnedAsync(query.Id, owner, ct, isolated: true) : null;
            if (item is null || executions is null || item.Requester is not { } ownerId)
                return CallResult<OperatorIsolatedQuestionView>.Failed(CallStatus.NotFound);
            var execution = await executions.ReadAsync(item.Id.Value, ownerId, ct);
            var stopped = item.CancelledAt is not null;
            var ended = stopped || item.DeadlineAt <= clock.GetUtcNow() || item.Status == WorkStatus.Failed;
            var status = execution?.State is "Unknown" ? "Unknown"
                : stopped ? execution is null || execution.ProcessStopped ? "Cancelled" : "Stopping"
                : ended && execution is { ProcessStopped: false } ? "Unknown"
                : execution?.State is "Failed" or "Refused" ? execution.State : item.Status;
            if (execution is not null && (stopped || item.Status != WorkStatus.Completed || execution.State != "Succeeded" || !execution.ProcessStopped))
                execution = execution with { Interpretation = null };
            // Permission may have changed while the private result was read.
            if (await admission.OwnedAsync(query.Id, ownerId, ct, isolated: true) is null)
                return CallResult<OperatorIsolatedQuestionView>.Failed(CallStatus.NotFound);
            return CallResult<OperatorIsolatedQuestionView>.Ok(new(item.Id.Value, OperatorNodeAdmission.Read(item.Payload)!.Text,
                status, execution, item.OutcomeCode));
        }
    }
}
