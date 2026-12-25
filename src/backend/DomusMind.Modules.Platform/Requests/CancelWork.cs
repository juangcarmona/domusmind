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
/// The member who made a request cancels it. Every part stops: queued parts are cancelled, a running part is refused on its
/// next call, and no answer is shown afterwards (ADR-0022 decision 5). Another member and an unknown id both get 404.
/// </summary>
internal static class CancelWork
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/agent-requests/{id:guid}/cancel", async (Guid id, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(id), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .RequireAuthorization()
            .WithTags("Agent requests")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(Guid Id) : ICommand<CallResult<bool>>;

    internal sealed class Handler(ICurrentUser currentUser, WorkQueue queue) : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (currentUser.UserId is not { } member)
                return CallResult<bool>.Failed(CallStatus.Unauthorized);

            var item = await queue.GetAsync(new WorkItemId(command.Id), cancellationToken);
            if (item is null || item.Kind != AgentRequestPayload.Kind || item.Depth != 0 || AgentRequestPayload.RequestedBy(item.Payload) != member)
                return CallResult<bool>.Failed(CallStatus.NotFound);
            if (item.CancelledAt is not null)
                return CallResult<bool>.Ok(true);
            if (item.Status is not (WorkStatus.Queued or WorkStatus.Claimed))
                return CallResult<bool>.Failed(CallStatus.Conflict);

            return await queue.CancelTreeAsync(item.Id.Value, cancellationToken)
                ? CallResult<bool>.Ok(true)
                : CallResult<bool>.Failed(CallStatus.Conflict);
        }
    }
}
