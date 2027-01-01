using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Tasks;

internal static class MoveRoutineDay
{
    internal sealed record Slot(DateOnly Date, TimeOnly? Time, TimeOnly? EndTime);
    internal sealed record Command(Guid RoutineId, DateOnly Original, Slot? Slot, Guid RequestedByUserId) : ICommand<bool>;

    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        const string path = "/api/routines/{id:guid}/occurrences/{date}/move";
        routes.MapPut(path, (Guid id, DateOnly date, Slot slot, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            Handle(id, date, slot, user, commands, ct)).RequireAuthorization().WithTags("Routines");
        routes.MapDelete(path, (Guid id, DateOnly date, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            Handle(id, date, null, user, commands, ct)).RequireAuthorization().WithTags("Routines");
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
}
