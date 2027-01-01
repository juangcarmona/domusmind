namespace DomusMind.Modules.Tasks.Contracts;

/// <summary>Read model of a household task for agenda, timeline and chat projections.</summary>
public sealed record TaskItem(
    Guid Id,
    Guid FamilyId,
    string Title,
    DateOnly? DueDate,
    TimeOnly? DueTime,
    string Status,
    string Color,
    Guid? AreaId,
    Guid? AssigneeId,
    string? Description = null,
    Guid? CreatedByMemberId = null);

/// <summary>Read model of a routine for agenda, timeline and chat projections.</summary>
public sealed record RoutineItem(
    Guid Id,
    Guid FamilyId,
    string Name,
    string Scope,
    string Color,
    string Status,
    Guid? AreaId,
    string Frequency,
    IReadOnlyCollection<DayOfWeek> DaysOfWeek,
    IReadOnlyCollection<int> DaysOfMonth,
    int? MonthOfYear,
    TimeOnly? Time,
    TimeOnly? EndTime,
    IReadOnlyCollection<Guid> TargetMemberIds,
    Guid? CreatedByMemberId = null);

/// <summary>A routine on one of its days, as it was defined on that day.</summary>
public sealed record RoutineOccurrence(
    DateOnly Date,
    Guid RoutineId,
    string Name,
    string Scope,
    string Color,
    string Frequency,
    TimeOnly? Time,
    TimeOnly? EndTime,
    IReadOnlyCollection<Guid> TargetMemberIds,
    DateOnly? OriginalDate = null,
    bool Moved = false)
{
    /// <summary>Whether the routine applies to the member: household scope or an explicit target.</summary>
    public bool AppliesTo(Guid memberId) => Scope == "Household" || TargetMemberIds.Contains(memberId);
}

public enum TaskOrder
{
    /// <summary>Stable identifier order.</summary>
    ById,

    /// <summary>Due date, then due time, then identifier; undated tasks last.</summary>
    ByDueDate,
}

/// <summary>
/// Filter for <see cref="ITaskReader.ListAsync"/>. The due window is inclusive; when
/// <see cref="IncludeUndated"/> is set, tasks without a due date also match.
/// </summary>
public sealed record TaskListFilter(
    bool PendingOnly = false,
    Guid? AssigneeId = null,
    DateOnly? DueFrom = null,
    DateOnly? DueTo = null,
    bool IncludeUndated = false,
    IReadOnlyCollection<Guid>? Ids = null,
    TaskOrder Order = TaskOrder.ById,
    int? Limit = null);
