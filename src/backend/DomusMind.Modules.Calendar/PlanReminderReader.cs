using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Family.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

internal sealed class PlanReminderReader(CalendarDbContext db, IHouseholdReader household) : IPlanReminderReader
{
    public async Task<IReadOnlyList<PlanReminderOccurrence>> GetDueAsync(Guid familyId, DateTime after, DateTime until, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(until);
        // The offsets are stored as text, so the database can only tell the Plans that have some.
        var plans = await db.Set<CalendarEvent>().FromSqlInterpolated($"""
            SELECT * FROM calendar.calendar_events
            WHERE family_id = {familyId} AND status = {nameof(EventStatus.Scheduled)} AND event_date >= {today} AND reminder_offsets <> '[]'
            """).AsNoTracking().ToListAsync(cancellationToken);
        if (plans.Count == 0) return [];

        var quiet = await QuietHoursAsync(familyId, cancellationToken);
        return [.. plans.SelectMany(plan => plan.ReminderOffsets.Select(minutes => Occurrence(plan, minutes, quiet)))
            .Where(reminder => reminder.SentAt > after && reminder.SentAt <= until && reminder.StartsAt > until)
            .OrderBy(reminder => reminder.SentAt).ThenBy(reminder => reminder.StartsAt)];
    }

    public async Task<PlanReminderOccurrence?> FindAsync(Guid familyId, Guid planId, int minutesBefore, CancellationToken cancellationToken)
    {
        var (id, family) = (CalendarEventId.From(planId), FamilyId.From(familyId));
        var plan = await db.Set<CalendarEvent>().AsNoTracking().SingleOrDefaultAsync(e => e.Id == id && e.FamilyId == family, cancellationToken);
        return plan is null || plan.Status != EventStatus.Scheduled || !plan.ReminderOffsets.Contains(minutesBefore)
            ? null
            : Occurrence(plan, minutesBefore, await QuietHoursAsync(familyId, cancellationToken));
    }

    private async Task<QuietHours> QuietHoursAsync(Guid familyId, CancellationToken cancellationToken) =>
        (await household.GetSettingsAsync(familyId, cancellationToken))?.QuietHours ?? QuietHours.Default;

    private static PlanReminderOccurrence Occurrence(CalendarEvent plan, int minutes, QuietHours quiet)
    {
        var starts = ReminderTiming.FallsAt(plan.Time.Date, plan.Time.Time, 0);
        var ownTime = plan.OwnTimeReminders.Contains(minutes);
        return new(plan.Id.Value, minutes, ownTime, plan.Title.Value, starts, plan.Time.Time is not null,
            ReminderTiming.SentAt(starts, ReminderTiming.FallsAt(plan.Time.Date, plan.Time.Time, minutes), quiet, ownTime),
            [.. plan.ParticipantIds.Select(person => person.Value)]);
    }
}
