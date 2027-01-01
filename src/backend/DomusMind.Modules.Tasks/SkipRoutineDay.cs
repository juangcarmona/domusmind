using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Tasks;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Tasks;

internal static class SkipRoutineDay
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        const string path = "/api/routines/{id:guid}/occurrences/{date}/skip";
        routes.MapPut(path, Handle).Produces<SkipRoutineDayResponse>().RequireAuthorization().WithTags("Routines");
        routes.MapDelete(path, Handle).Produces<SkipRoutineDayResponse>().RequireAuthorization().WithTags("Routines");
    }

    private static async Task<IResult> Handle(Guid id, DateOnly date, HttpRequest request, ICurrentUser user,
        ICommandDispatcher commands, CancellationToken ct)
    {
        if (!user.IsAuthenticated || user.UserId is null) return Results.Unauthorized();
        try
        {
            var skipped = await commands.Dispatch(new Command(id, date, HttpMethods.IsPut(request.Method), user.UserId.Value), ct);
            return Results.Ok(new SkipRoutineDayResponse(skipped));
        }
        catch (TasksException ex)
        {
            return TasksEndpointErrors.Result(ex);
        }
    }

    internal sealed record Command(Guid RoutineId, DateOnly Date, bool Skipped, Guid RequestedByUserId) : ICommand<bool>;

    internal sealed class Handler(RoutineDayChanges changes) : ICommandHandler<Command, bool>
    {
        public async Task<bool> Handle(Command command, CancellationToken cancellationToken)
        {
            await changes.ChangeAsync(command.RoutineId, command.RequestedByUserId, (routine, today) =>
                routine.SetSkipped(command.Date, today, command.Skipped), cancellationToken);
            return command.Skipped;
        }
    }
}
