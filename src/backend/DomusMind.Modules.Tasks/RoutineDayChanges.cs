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
        CancellationToken cancellationToken, DateOnly? approveQuietHoursFor = null)
    {
        var id = RoutineId.From(routineId);
        var routine = await db.Set<Routine>().SingleOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new TasksException(TasksErrorCode.RoutineNotFound, "Routine was not found.");

        if (!await authorization.CanAccessFamilyAsync(userId, routine.FamilyId.Value, cancellationToken))
            throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");

        if (approveQuietHoursFor is not null &&
            (await household.FindMemberByAccountAsync(routine.FamilyId.Value, userId, cancellationToken))?.Role != "Adult")
            throw new TasksException(TasksErrorCode.AccessDenied, "Only an adult can send a reminder in quiet hours. Choose another time.");

        var today = await household.TodayAsync(routine.FamilyId, cancellationToken);
        try
        {
            change(routine, today);
            if (approveQuietHoursFor is { } original)
            {
                routine.ApproveQuietHours(original);
                await RoutineReminderTiming.ValidateExceptionAsync(routine, today, household, cancellationToken);
            }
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
