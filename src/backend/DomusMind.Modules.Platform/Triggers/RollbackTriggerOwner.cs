using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>Gives the trigger back to the owner it had before the last transfer, once. Like a transfer, it touches no occurrence.</summary>
internal static class RollbackTriggerOwner
{
    public static void MapEndpoint(RouteGroupBuilder group) =>
        group.MapPost("/{id:guid}/owner/rollback", async (Guid id, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(id), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status422UnprocessableEntity);

    internal sealed record Command(Guid Id) : ICommand<CallResult<bool>>;

    internal sealed class Handler(ITriggerCallers callers, IUserFamilyAccessReader households, PlatformDbContext db, TimeProvider clock)
        : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (await callers.ResolveAsync(cancellationToken) is not { } caller) return CallResult<bool>.Failed(CallStatus.Forbidden);
            var previous = await db.WorkTriggers.AsNoTracking()
                .Where(t => t.Id == new TriggerId(command.Id) && t.HouseholdId == caller.HouseholdId).Select(t => t.PreviousOwnerId).SingleOrDefaultAsync(cancellationToken);
            if (previous is { } owner && await households.GetFamilyIdForUserAsync(owner, cancellationToken) != caller.HouseholdId)
                return CallResult<bool>.Failed(CallStatus.Unprocessable);
            return await TriggerMutation.ApplyAsync(callers, db, command.Id, trigger => trigger.RollbackOwner(clock.GetUtcNow()), cancellationToken);
        }
    }
}
