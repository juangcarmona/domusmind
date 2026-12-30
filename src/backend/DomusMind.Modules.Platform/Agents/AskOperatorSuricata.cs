using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Requests;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Agents;

internal static class AskOperatorSuricata
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapPost("/api/operator-agents/suricata/requests",
        async (NewOperatorQuestion body, ICommandDispatcher commands, CancellationToken ct) =>
            (await commands.Dispatch(new Command(body), ct)).ToHttp(value => Results.Accepted($"/api/operator-agents/suricata/requests/{value.Id}", value)))
        .RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); })
        .Produces<OperatorQuestionAccepted>(StatusCodes.Status202Accepted).Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden).Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(NewOperatorQuestion Body) : ICommand<CallResult<OperatorQuestionAccepted>>;
    internal sealed class Handler(ICurrentUser user, OperatorNodeAdmission admission, WorkQueue queue,
        TimeProvider clock, IOptions<WorkQueueOptions> options) : ICommandHandler<Command, CallResult<OperatorQuestionAccepted>>
    {
        public async Task<CallResult<OperatorQuestionAccepted>> Handle(Command command, CancellationToken ct)
        {
            var body = command.Body;
            if (body.Text?.Trim() is not { Length: > 0 and <= CreateAgentRequest.MaxTextLength } text || body.RequestId == Guid.Empty)
                return CallResult<OperatorQuestionAccepted>.Failed(CallStatus.Invalid);
            if (user.UserId is not { } owner || await admission.ProfileAsync(owner, ct) is not { } profile)
                return CallResult<OperatorQuestionAccepted>.Failed(CallStatus.Forbidden);
            if (body.Revision != profile.Revision) return CallResult<OperatorQuestionAccepted>.Failed(CallStatus.Conflict);
            var id = await queue.EnqueueAsync(new(OperatorNodeWork.Kind, OperatorNodeWork.Agent,
                OperatorNodeAdmission.Write(new(owner, profile.NodeId, profile.Revision, text)),
                $"operator-node:{owner:N}:{profile.Revision:N}:{body.RequestId:N}",
                clock.GetUtcNow() + options.Value.RequestDeadline, 1, Requester: owner, Routing: WorkRouting.LocalOnly), ct);
            return CallResult<OperatorQuestionAccepted>.Ok(new(id.Value));
        }
    }
}
