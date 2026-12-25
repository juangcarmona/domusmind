using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>
/// Moves the trigger to another member of its household, who is then told about its future occurrences. It creates, repeats and
/// cancels no occurrence: each occurrence keeps the one owner it was created under. The previous owner is kept for one rollback.
/// </summary>
internal static class TransferTriggerOwner
{
    public static void MapEndpoint(RouteGroupBuilder group) =>
        group.MapPost("/{id:guid}/owner", async (Guid id, NewOwner body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(id, body.OwnerId), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status422UnprocessableEntity);

    internal sealed record Command(Guid Id, Guid OwnerId) : ICommand<CallResult<bool>>;

    internal sealed class Handler(ITriggerCallers callers, IUserFamilyAccessReader households, PlatformDbContext db, TimeProvider clock)
        : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (await callers.ResolveAsync(cancellationToken) is not { } caller) return CallResult<bool>.Failed(CallStatus.Forbidden);
            if (await households.GetFamilyIdForUserAsync(command.OwnerId, cancellationToken) != caller.HouseholdId)
                return CallResult<bool>.Failed(CallStatus.Unprocessable);
            return await TriggerMutation.ApplyAsync(callers, db, command.Id, trigger => trigger.TransferTo(command.OwnerId, clock.GetUtcNow()), cancellationToken);
        }
    }
}

internal sealed record NewOwner(Guid OwnerId);
