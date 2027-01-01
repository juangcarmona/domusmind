namespace DomusMind.Contracts.Tasks;

public sealed record RoutineListItem(
    Guid RoutineId,
    Guid FamilyId,
    string Name,
    string Scope,
    string Color,
    string Frequency,
    IReadOnlyCollection<DayOfWeek> DaysOfWeek,
    IReadOnlyCollection<int> DaysOfMonth,
    int? MonthOfYear,
    TimeOnly? Time,
    TimeOnly? EndTime,
    IReadOnlyCollection<Guid> TargetMemberIds,
    string Status,
    Guid? AreaId,
    DateTime CreatedAtUtc,
    bool LastDayOfMonth = false,
    DateOnly? PausedUntil = null,
    DateOnly? EndDate = null,
    DateOnly? HouseholdToday = null,
    IReadOnlyCollection<DateOnly>? SkippedDays = null,
    Guid? CreatedByMemberId = null,
    RoutineReminder? Reminder = null,
    TimeOnly? QuietHoursExceptionStart = null,
    IReadOnlyCollection<DateOnly>? QuietHoursExceptionDates = null);
    
public sealed record RoutineListResponse(
    IReadOnlyCollection<RoutineListItem> Routines);
