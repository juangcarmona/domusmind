namespace DomusMind.Modules.Calendar.Contracts;

/// <summary>
/// One reminder of a scheduled Plan. The times are the ones of the household, without a zone. SentAt already takes its quiet
/// hours into account; AtItsOwnTime says that an adult chose to send it in them.
/// </summary>
public sealed record PlanReminderOccurrence(Guid PlanId, int MinutesBefore, bool AtItsOwnTime, string Title, DateTime StartsAt,
    bool HasTime, DateTime SentAt, IReadOnlyList<Guid> ParticipantIds);

/// <summary>Tells the module that delivers messages which reminders are due. Calendar decides when, and delivers none.</summary>
public interface IPlanReminderReader
{
    /// <summary>The reminders whose time came after one moment and until another, for Plans that have not started by then.</summary>
    Task<IReadOnlyList<PlanReminderOccurrence>> GetDueAsync(Guid familyId, DateTime after, DateTime until, CancellationToken cancellationToken);

    /// <summary>The reminder as it is now, or null when the Plan or the reminder is gone or the Plan is cancelled.</summary>
    Task<PlanReminderOccurrence?> FindAsync(Guid familyId, Guid planId, int minutesBefore, CancellationToken cancellationToken);
}
