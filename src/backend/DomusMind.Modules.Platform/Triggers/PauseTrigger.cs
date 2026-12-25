using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>Pauses an enabled trigger: future occurrences stop and the reviewed settings stay (LC-WORK-TRIGGER PAUSE). An occurrence already running ends on its own.</summary>
internal static class PauseTrigger
{
    public static void MapEndpoint(RouteGroupBuilder group) =>
        group.MapPost("/{id:guid}/pause", async (Guid id, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(id), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(Guid Id) : ICommand<CallResult<bool>>;

    internal sealed class Handler(ITriggerCallers callers, PlatformDbContext db, TimeProvider clock) : ICommandHandler<Command, CallResult<bool>>
    {
        public Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken) =>
            TriggerMutation.ApplyAsync(callers, db, command.Id, trigger => trigger.Pause(clock.GetUtcNow()), cancellationToken);
    }
}
