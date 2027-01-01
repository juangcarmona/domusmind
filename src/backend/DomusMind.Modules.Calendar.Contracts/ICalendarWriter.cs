namespace DomusMind.Modules.Calendar.Contracts;

/// <summary>Writes other modules may request from Calendar. Each call is one Calendar use case with its own authorization.</summary>
public interface ICalendarWriter
{
    Task<CalendarPlanRecord?> LockPlanAsync(Guid familyId, Guid planId, System.Data.Common.DbTransaction transaction,
        CancellationToken cancellationToken);

    Task CancelPlanAsync(Guid planId, Guid userId, CancellationToken cancellationToken);

    Task ReschedulePlanAsync(Guid planId, DateOnly date, TimeOnly? time, DateOnly? endDate, TimeOnly? endTime,
        Guid userId, CancellationToken cancellationToken);

    Task<ScheduleEventResponse> SchedulePlanAsync(string title, Guid familyId, string date, string? time,
        string? endDate, string? endTime, string? description, string? color,
        IReadOnlyCollection<Guid>? participantMemberIds, Guid? areaId, Guid requestedByUserId,
        CancellationToken cancellationToken);
}
