using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

internal static class CancelIsolatedSuricata
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapPost("/api/operator-agents/suricata/isolated/requests/{id:guid}/cancel",
        async (Guid id, ICommandDispatcher commands, CancellationToken ct) =>
            (await commands.Dispatch(new Command(id), ct)).ToHttp(_ => Results.Accepted()))
        .RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); })
        .Produces(StatusCodes.Status202Accepted).Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound).Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(Guid Id) : ICommand<CallResult<bool>>;
    internal sealed class Handler(ICurrentUser user, OperatorNodeAdmission admission, WorkQueue queue) : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken ct)
        {
            var item = user.UserId is { } owner ? await admission.OwnedAsync(command.Id, owner, ct, isolated: true) : null;
            if (item is null) return CallResult<bool>.Failed(CallStatus.NotFound);
            if (item.CancelledAt is not null) return CallResult<bool>.Ok(true);
            return item.Status is WorkStatus.Queued or WorkStatus.Claimed && await queue.CancelTreeAsync(item.Id.Value, ct)
                ? CallResult<bool>.Ok(true) : CallResult<bool>.Failed(CallStatus.Conflict);
        }
    }
}
