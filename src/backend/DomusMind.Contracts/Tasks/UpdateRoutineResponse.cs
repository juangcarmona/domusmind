namespace DomusMind.Contracts.Tasks;

public sealed record UpdateRoutineResponse(
    Guid RoutineId,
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
    bool LastDayOfMonth = false,
    DateOnly? EndDate = null,
    RoutineReminder? Reminder = null);
