using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Agents;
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
        public Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            _ = currentUser; _ = queue;
            throw new NotImplementedException();
        }
    }
}
