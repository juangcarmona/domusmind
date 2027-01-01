using DomusMind.Domain.Calendar;
using DomusMind.Modules.Calendar.Contracts;

namespace DomusMind.Modules.Calendar;

internal static class CalendarPlanMapping
{
    public static CalendarPlanRecord ToRecord(this CalendarEvent plan) => new(
        plan.Id.Value,
        plan.FamilyId.Value,
        plan.Title.Value,
        plan.Description,
        plan.Status.ToString(),
        plan.Color.Value,
        plan.AreaId?.Value,
        plan.Time.Date,
        plan.Time.Time,
        plan.Time.EndDate,
        plan.Time.EndTime,
        plan.ParticipantIds.Select(p => p.Value).ToArray(),
        plan.ReminderOffsets.ToArray(),
        plan.CreatedAtUtc)
    {
        CreatedByMemberId = plan.CreatedByMemberId?.Value,
        OwnTimeReminders = plan.OwnTimeReminders.ToArray(),
    };
}
