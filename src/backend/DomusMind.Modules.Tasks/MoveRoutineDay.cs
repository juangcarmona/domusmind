using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Tasks;

internal static class MoveRoutineDay
{
    internal sealed record Slot(DateOnly Date, TimeOnly? Time, TimeOnly? EndTime, bool AtItsOwnTime = false);
    internal sealed record Command(Guid RoutineId, DateOnly Original, Slot? Slot, Guid RequestedByUserId) : ICommand<bool>;

    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        const string path = "/api/routines/{id:guid}/occurrences/{date}/move";
        routes.MapPut(path, (Guid id, DateOnly date, Slot slot, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            Handle(id, date, slot, user, commands, ct)).RequireAuthorization().WithTags("Routines")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);
        routes.MapDelete(path, (Guid id, DateOnly date, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            Handle(id, date, null, user, commands, ct)).RequireAuthorization().WithTags("Routines")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> Handle(Guid id, DateOnly date, Slot? slot, ICurrentUser user,
        ICommandDispatcher commands, CancellationToken ct)
    {
        if (!user.IsAuthenticated || user.UserId is null) return Results.Unauthorized();
        try
        {
            await commands.Dispatch(new Command(id, date, slot, user.UserId.Value), ct);
            return Results.NoContent();
        }
        catch (TasksException ex)
        {
            return TasksEndpointErrors.Result(ex);
        }
    }

    internal sealed class Handler(RoutineDayChanges changes) : ICommandHandler<Command, bool>
    {
        public async Task<bool> Handle(Command command, CancellationToken cancellationToken)
        {
            await changes.ChangeAsync(command.RoutineId, command.RequestedByUserId, (routine, today) =>
                routine.Move(command.Original, today, command.Slot?.Date, command.Slot?.Time, command.Slot?.EndTime),
                cancellationToken, command.Slot?.AtItsOwnTime == true ? command.Original : null);
            return command.Slot is not null;
        }
    }
}
