using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Tasks;
using DomusMind.Domain.Tasks;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Tasks.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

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

    internal sealed class Handler(TasksDbContext db, IEventLogWriter events, IFamilyAuthorizationService authorization,
        IHouseholdReader household) : ICommandHandler<Command, bool>, ICommandHandler<MoveRoutineDay.Command, bool>
    {
        public Task<bool> Handle(Command command, CancellationToken cancellationToken) =>
            ChangeAsync(command.RoutineId, command.RequestedByUserId, (routine, today) =>
                routine.SetSkipped(command.Date, today, command.Skipped), command.Skipped, cancellationToken);

        public Task<bool> Handle(MoveRoutineDay.Command command, CancellationToken cancellationToken) =>
            ChangeAsync(command.RoutineId, command.RequestedByUserId, (routine, today) =>
                routine.Move(command.Original, today, command.Slot?.Date, command.Slot?.Time, command.Slot?.EndTime),
                command.Slot is not null, cancellationToken);

        private async Task<bool> ChangeAsync(Guid routineId, Guid userId, Action<Routine, DateOnly> change, bool applied,
            CancellationToken cancellationToken)
        {
            var id = RoutineId.From(routineId);
            var routine = await db.Set<Routine>().SingleOrDefaultAsync(r => r.Id == id, cancellationToken)
                ?? throw new TasksException(TasksErrorCode.RoutineNotFound, "Routine was not found.");

            if (!await authorization.CanAccessFamilyAsync(userId, routine.FamilyId.Value, cancellationToken))
                throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");

            var today = await household.TodayAsync(routine.FamilyId, cancellationToken);
            try
            {
                change(routine, today);
            }
            catch (InvalidOperationException ex)
            {
                throw new TasksException(TasksErrorCode.InvalidInput, ex.Message);
            }

            if (routine.DomainEvents.Count > 0)
            {
                await events.WriteAsync([routine], cancellationToken);
                routine.ClearDomainEvents();
            }
            return applied;
        }
    }
}
