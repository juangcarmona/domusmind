using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

internal static class CancelRepositoryApplication
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapPost("/api/operator-agents/suricata/application/requests/{id:guid}/cancel",
        async (Guid id, ICommandDispatcher commands, CancellationToken ct) =>
            (await commands.Dispatch(new Command(id), ct)).ToHttp(_ => Results.Accepted()))
        .RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); }).Produces(StatusCodes.Status202Accepted)
        .Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden).Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(Guid Id) : ICommand<CallResult<bool>>;
    internal sealed class Handler(ICurrentUser user, IRepositoryApplicationProfile profile, WorkQueue queue,
        IRepositoryApplicationWork work, IConfirmedRepositoryApplications? confirmations = null) : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken ct)
        {
            var current = user.UserId is { } owner ? profile.Current(owner) : null;
            if (current is null || confirmations is null) return CallResult<bool>.Failed(CallStatus.Forbidden);
            var application = await confirmations.ReadAsync(command.Id, ct);
            if (application is null || application.OwnerAccountId != current.OwnerAccountId || application.NodeId != current.NodeId
                || application.ProfileRevision != current.Revision || await work.ReadAsync(application.RootWorkId, command.Id, current.OwnerAccountId, ct) is null)
                return CallResult<bool>.Failed(CallStatus.NotFound);
            var state = await work.ReadAsync(application.RootWorkId, command.Id, current.OwnerAccountId, ct);
            if (state?.Cancelled == true) return CallResult<bool>.Ok(true);
            return state?.Status is "queued" or "claimed" && await queue.CancelTreeAsync(application.RootWorkId, ct)
                ? CallResult<bool>.Ok(true) : CallResult<bool>.Failed(CallStatus.Conflict);
        }
    }
}
