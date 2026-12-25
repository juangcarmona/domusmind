namespace DomusMind.Modules.Calendar.Contracts;

/// <summary>Writes other modules may request from Calendar. Each call is one Calendar use case with its own authorization.</summary>
public interface ICalendarWriter
{
    Task<ScheduleEventResponse> SchedulePlanAsync(string title, Guid familyId, string date, string? time,
        string? endDate, string? endTime, string? description, string? color,
        IReadOnlyCollection<Guid>? participantMemberIds, Guid? areaId, Guid requestedByUserId,
        CancellationToken cancellationToken);

    Task<RescheduleEventResponse> ReschedulePlanAsync(Guid planId, string date, string? time, string? endDate,
        string? endTime, string? title, string? description, string? color, Guid requestedByUserId,
        CancellationToken cancellationToken);

    Task AddReminderAsync(Guid planId, int minutesBefore, Guid requestedByUserId, CancellationToken cancellationToken);

    Task<TimelineNoteItem> AddTimelineNoteAsync(Guid familyId, string text, DateOnly date, Guid requestedByUserId,
        CancellationToken cancellationToken);
}
