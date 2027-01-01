using System.Data.Common;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.EntityFrameworkCore;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Calendar.Contracts;

namespace DomusMind.Modules.Calendar;

/// <summary>Runs the Calendar use cases for other modules through the command dispatcher.</summary>
internal sealed class CalendarWriter(ICommandDispatcher commands, CalendarDbContext db, ICalendarPlanReader plans) : ICalendarWriter
{
    // Hold the row through the command, event log and consumption of the offer.
    public async Task<CalendarPlanRecord?> LockPlanAsync(Guid familyId, Guid planId, DbTransaction transaction,
        CancellationToken cancellationToken)
    {
        db.Database.SetDbConnection(transaction.Connection!, contextOwnsConnection: false);
        await db.Database.UseTransactionAsync(transaction, cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM calendar.calendar_events WHERE family_id = {familyId} AND id = {planId} FOR UPDATE", cancellationToken);
        return await plans.FindAsync(familyId, planId, cancellationToken);
    }

    public Task CancelPlanAsync(Guid planId, Guid userId, CancellationToken cancellationToken) =>
        commands.Dispatch(new CancelEvent.Command(planId, userId), cancellationToken);

    public Task ReschedulePlanAsync(Guid planId, DateOnly date, TimeOnly? time, DateOnly? endDate, TimeOnly? endTime,
        Guid userId, CancellationToken cancellationToken) =>
        commands.Dispatch(new RescheduleEvent.Command(planId, date.ToString("yyyy-MM-dd"), time?.ToString("HH:mm"),
            endDate?.ToString("yyyy-MM-dd"), endTime?.ToString("HH:mm"), null, null, null, userId), cancellationToken);

    public Task<ScheduleEventResponse> SchedulePlanAsync(string title, Guid familyId, string date, string? time,
        string? endDate, string? endTime, string? description, string? color,
        IReadOnlyCollection<Guid>? participantMemberIds, Guid? areaId, Guid requestedByUserId,
        CancellationToken cancellationToken) =>
        commands.Dispatch(new ScheduleEvent.Command(title, familyId, date, time, endDate, endTime, description, color,
            participantMemberIds, areaId, requestedByUserId), cancellationToken);
}
