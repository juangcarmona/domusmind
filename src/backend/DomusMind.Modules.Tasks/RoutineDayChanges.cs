using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Tasks;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Tasks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Tasks;

internal sealed class RoutineDayChanges(TasksDbContext db, IEventLogWriter events, IFamilyAuthorizationService authorization,
    IHouseholdReader household)
{
    internal async Task ChangeAsync(Guid routineId, Guid userId, Action<Routine, DateOnly> change,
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
    }
}
