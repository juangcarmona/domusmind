using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Calendar.Contracts;

namespace DomusMind.Modules.Calendar;

/// <summary>Runs the Calendar use cases for other modules through the command dispatcher.</summary>
internal sealed class CalendarWriter(ICommandDispatcher commands) : ICalendarWriter
{
    public Task<ScheduleEventResponse> SchedulePlanAsync(string title, Guid familyId, string date, string? time,
        string? endDate, string? endTime, string? description, string? color,
        IReadOnlyCollection<Guid>? participantMemberIds, Guid? areaId, Guid requestedByUserId,
        CancellationToken cancellationToken) =>
        commands.Dispatch(new ScheduleEvent.Command(title, familyId, date, time, endDate, endTime, description, color,
            participantMemberIds, areaId, requestedByUserId), cancellationToken);

    public Task<RescheduleEventResponse> ReschedulePlanAsync(Guid planId, string date, string? time, string? endDate,
        string? endTime, string? title, string? description, string? color, Guid requestedByUserId,
        CancellationToken cancellationToken) =>
        commands.Dispatch(new RescheduleEvent.Command(planId, date, time, endDate, endTime, title, description, color,
            requestedByUserId), cancellationToken);

    public async Task AddReminderAsync(Guid planId, int minutesBefore, Guid requestedByUserId,
        CancellationToken cancellationToken) =>
        await commands.Dispatch(new AddReminder.Command(planId, minutesBefore, requestedByUserId), cancellationToken);

    public Task<TimelineNoteItem> AddTimelineNoteAsync(Guid familyId, string text, DateOnly date,
        Guid requestedByUserId, CancellationToken cancellationToken) =>
        commands.Dispatch(new AddTimelineNote.Command(familyId, text, date, requestedByUserId), cancellationToken);
}
