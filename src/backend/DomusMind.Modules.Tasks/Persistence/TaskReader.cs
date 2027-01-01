using DomusMind.Domain.Family;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Tasks.Persistence;

internal sealed class TaskReader(TasksDbContext db, IHouseholdReader household) : ITaskReader, IRoutineReminderReader
{
    public async Task<IReadOnlyList<TaskItem>> ListAsync(
        Guid familyId, TaskListFilter filter, CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var query = db.Set<HouseholdTask>().AsNoTracking().Where(task => task.FamilyId == family);
        if (filter.PendingOnly)
            query = query.Where(task => task.Status == HouseholdTaskStatus.Pending);
        if (filter.AssigneeId is { } assignee)
        {
            var member = MemberId.From(assignee);
            query = query.Where(task => task.AssigneeId == member);
        }
        if (filter.Ids is { } ids)
        {
            var taskIds = ids.Select(TaskId.From).ToArray();
            query = query.Where(task => taskIds.Contains(task.Id));
        }
        if (filter.DueFrom is not null || filter.DueTo is not null || filter.IncludeUndated)
        {
            var from = filter.DueFrom ?? DateOnly.MinValue;
            var to = filter.DueTo ?? DateOnly.MaxValue;
            var includeUndated = filter.IncludeUndated;
            query = query.Where(task => includeUndated && task.Schedule.Date == null
                || task.Schedule.Date >= from && task.Schedule.Date <= to);
        }
        var ordered = filter.Order == TaskOrder.ByDueDate
            ? query.OrderBy(task => task.Schedule.Date).ThenBy(task => task.Schedule.Time).ThenBy(task => task.Id)
            : query.OrderBy(task => task.Id);
        var limited = filter.Limit is { } limit ? ordered.Take(limit) : ordered;
        var rows = await limited.ToListAsync(cancellationToken);
        return rows.Select(task => new TaskItem(
            task.Id.Value, task.FamilyId.Value, task.Title.Value, task.Schedule.Date, task.Schedule.Time,
            task.Status.ToString(), task.Color.Value, task.AreaId?.Value, task.AssigneeId?.Value, task.Description, task.CreatedByMemberId)).ToArray();
    }

    public async Task<IReadOnlyList<RoutineItem>> ListRoutinesAsync(
        Guid familyId, CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var today = await household.TodayAsync(family, cancellationToken);
        var rows = await db.Set<Routine>().AsNoTracking().Include("_targetMembers").Where(routine => routine.FamilyId == family)
            .OrderBy(routine => routine.Id).ToListAsync(cancellationToken);
        return rows.Select(routine => new RoutineItem(
            routine.Id.Value, routine.FamilyId.Value, routine.Name.Value, routine.Scope.ToString(),
            routine.Color.Value, routine.StatusOn(today).ToString(), routine.AreaId?.Value,
            routine.Schedule.Frequency.ToString(), routine.Schedule.DaysOfWeek.ToArray(),
            routine.Schedule.DaysOfMonth.ToArray(), routine.Schedule.MonthOfYear, routine.Schedule.Time,
            routine.Schedule.EndTime, routine.TargetMemberIds.Select(member => member.Value).ToArray(), routine.CreatedByMemberId)).ToArray();
    }

    public async Task<IReadOnlyList<RoutineOccurrence>> ListRoutineOccurrencesAsync(
        Guid familyId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var routines = await db.Set<Routine>().AsNoTracking().Include("_targetMembers")
            .Where(routine => routine.FamilyId == family).OrderBy(routine => routine.Id).ToListAsync(cancellationToken);
        var occurrences = new List<RoutineOccurrence>();
        for (var date = from; date <= to; date = date.AddDays(1))
            foreach (var routine in routines)
                foreach (var (original, period, moved) in routine.OccurrencesOn(date))
                    occurrences.Add(new RoutineOccurrence(date, routine.Id.Value, period.Name.Value, period.Scope.ToString(),
                        period.Color.Value, period.Schedule.Frequency.ToString(), period.Schedule.Time,
                        period.Schedule.EndTime, period.TargetMemberIds.Select(member => member.Value).ToArray(), original, moved));
        return occurrences;
    }

    public async Task<IReadOnlyList<RoutineReminderOccurrence>> GetDueAsync(Guid familyId, DateTime after, DateTime until, CancellationToken ct)
    {
        var family = FamilyId.From(familyId);
        var routines = await db.Routines.AsNoTracking().Include("_targetMembers")
            .Where(r => r.FamilyId == family && r.Schedule.Reminder != null).ToListAsync(ct);
        if (routines.Count == 0) return [];

        var quiet = (await household.GetSettingsAsync(familyId, ct))?.QuietHours ?? QuietHours.Default;
        var due = new List<RoutineReminderOccurrence>();
        foreach (var routine in routines)
        {
            // A fixed time can be on the previous day. Quiet hours can move it one evening earlier.
            var lead = routine.Schedule.Reminder!.MinutesBefore ?? 1440;
            var first = DateOnly.FromDateTime(until);
            if (routine.Schedule.Reminder.MinutesBefore is not null)
            {
                // A long lead moves the search window, without scanning every intervening day.
                var earliest = DateOnly.FromDateTime(after.AddMinutes(lead).AddDays(-1));
                if (earliest > first) first = earliest;
            }
            var last = DateOnly.FromDateTime(until.AddMinutes(lead).AddDays(1));
            for (var date = first; date <= last; date = date.AddDays(1))
            {
                foreach (var occurrence in RemindersOn(routine, date, quiet))
                    if (occurrence.SentAt > after && occurrence.SentAt <= until &&
                        (!occurrence.HasTime || occurrence.StartsAt > until))
                        due.Add(occurrence);
            }
        }
        return due;
    }

    public async Task<IReadOnlySet<(Guid RoutineId, DateOnly Original)>> FutureMovesAsync(Guid familyId, DateOnly today, CancellationToken ct)
    {
        var family = FamilyId.From(familyId);
        var rows = await db.Routines.AsNoTracking().Where(r => r.FamilyId == family)
            .Select(r => new { r.Id, r.Exceptions }).ToListAsync(ct);
        return rows.SelectMany(r => r.Exceptions.Where(move => move.ReplacementDate >= today)
            .Select(move => (r.Id.Value, move.OriginalDate))).ToHashSet();
    }

    public async Task<RoutineReminderOccurrence?> FindAsync(Guid familyId, Guid routineId, DateOnly date, CancellationToken ct)
    {
        var family = FamilyId.From(familyId);
        var id = RoutineId.From(routineId);
        var routine = await db.Routines.AsNoTracking().Include("_targetMembers")
            .SingleOrDefaultAsync(r => r.FamilyId == family && r.Id == id, ct);
        if (routine is null) return null;
        var quiet = (await household.GetSettingsAsync(familyId, ct))?.QuietHours ?? QuietHours.Default;
        return RemindersOn(routine, routine.EffectiveDate(date), quiet).SingleOrDefault(item => item.OriginalDate == date);
    }

    private static IEnumerable<RoutineReminderOccurrence> RemindersOn(Routine routine, DateOnly date, QuietHours quiet)
    {
        foreach (var (original, period, _) in routine.OccurrencesOn(date))
        {
            if (period.Schedule.Reminder is not { } reminder) continue;
            var start = period.Schedule.Time;
            var timing = RoutineReminderTiming.Calculate(date, start, reminder, quiet, original);
            yield return new(routine.Id.Value, period.Name.Value, date.ToDateTime(start ?? TimeOnly.MinValue), start.HasValue,
                timing.SentAt, reminder.OverridesQuietHoursOn(original), [.. period.TargetMemberIds.Select(member => member.Value)], original);
        }
    }

    public async Task<IReadOnlyCollection<Guid>> GetExistingTaskIdsAsync(
        Guid familyId, IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var ids = taskIds.Select(TaskId.From).ToArray();
        var found = await db.Set<HouseholdTask>().AsNoTracking()
            .Where(task => task.FamilyId == family && ids.Contains(task.Id)).Select(task => task.Id)
            .ToListAsync(cancellationToken);
        return found.Select(id => id.Value).ToArray();
    }
}
