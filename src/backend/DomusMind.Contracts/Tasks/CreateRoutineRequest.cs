namespace DomusMind.Contracts.Tasks;

public sealed record CreateRoutineRequest(
    string Name,
    Guid FamilyId,
    string Scope,
    string Color,
    string Frequency,
    IReadOnlyCollection<DayOfWeek> DaysOfWeek,
    IReadOnlyCollection<int> DaysOfMonth,
    int? MonthOfYear,
    TimeOnly? Time,
    TimeOnly? EndTime,
    IReadOnlyCollection<Guid> TargetMemberIds,
    Guid? AreaId,
    bool LastDayOfMonth = false,
    DateOnly? EndDate = null,
    RoutineReminder? Reminder = null);