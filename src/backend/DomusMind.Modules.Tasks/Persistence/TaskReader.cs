using DomusMind.Domain.Family;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Tasks.Persistence;

internal sealed class TaskReader(TasksDbContext db) : ITaskReader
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
            task.Status.ToString(), task.Color.Value, task.AreaId?.Value, task.AssigneeId?.Value, task.Description)).ToArray();
    }

    public async Task<IReadOnlyList<RoutineItem>> ListRoutinesAsync(
        Guid familyId, bool activeOnly, int? limit, CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var query = db.Set<Routine>().AsNoTracking().Include("_targetMembers").Where(routine => routine.FamilyId == family);
        if (activeOnly)
            query = query.Where(routine => routine.Status == RoutineStatus.Active);
        var ordered = query.OrderBy(routine => routine.Id);
        var rows = await (limit is { } take ? ordered.Take(take) : ordered).ToListAsync(cancellationToken);
        return rows.Select(routine => new RoutineItem(
            routine.Id.Value, routine.FamilyId.Value, routine.Name.Value, routine.Scope.ToString(),
            routine.Kind.ToString(), routine.Color.Value, routine.Status.ToString(), routine.AreaId?.Value,
            routine.Schedule.Frequency.ToString(), routine.Schedule.DaysOfWeek.ToArray(),
            routine.Schedule.DaysOfMonth.ToArray(), routine.Schedule.MonthOfYear, routine.Schedule.Time,
            routine.Schedule.EndTime, routine.TargetMemberIds.Select(member => member.Value).ToArray())).ToArray();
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
                if (routine.OccurrenceOn(date) is { } period)
                    occurrences.Add(new RoutineOccurrence(date, routine.Id.Value, period.Name.Value, period.Scope.ToString(),
                        routine.Kind.ToString(), period.Color.Value, period.Schedule.Frequency.ToString(), period.Schedule.Time,
                        period.Schedule.EndTime, period.TargetMemberIds.Select(member => member.Value).ToArray()));
        return occurrences;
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
