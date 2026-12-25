using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>Removes a trigger. A removed trigger is final and starts nothing; its occurrences stay as history.</summary>
internal static class RemoveTrigger
{
    public static void MapEndpoint(RouteGroupBuilder group) =>
        group.MapDelete("/{id:guid}", async (Guid id, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(id), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(Guid Id) : ICommand<CallResult<bool>>;

    internal sealed class Handler(ITriggerCallers callers, PlatformDbContext db, TimeProvider clock) : ICommandHandler<Command, CallResult<bool>>
    {
        public Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken) =>
            TriggerMutation.ApplyAsync(callers, db, command.Id, trigger => trigger.Remove(clock.GetUtcNow()), cancellationToken);
    }
}
