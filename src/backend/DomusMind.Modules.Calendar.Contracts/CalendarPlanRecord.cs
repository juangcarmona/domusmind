namespace DomusMind.Modules.Calendar.Contracts;

/// <summary>A Plan (calendar event) as other modules read it. Status is the Calendar status name: Scheduled or Cancelled.</summary>
public sealed record CalendarPlanRecord(
    Guid Id,
    Guid FamilyId,
    string Title,
    string? Description,
    string Status,
    string Color,
    Guid? AreaId,
    DateOnly Date,
    TimeOnly? Time,
    DateOnly? EndDate,
    TimeOnly? EndTime,
    IReadOnlyList<Guid> ParticipantIds,
    IReadOnlyList<int> ReminderOffsets,
    DateTime CreatedAtUtc)
{
    public Guid? CreatedByMemberId { get; init; }
    public IReadOnlyList<int> OwnTimeReminders { get; init; } = [];

    public const string ScheduledStatus = "Scheduled";
    public const string CancelledStatus = "Cancelled";

    public bool MayChange(Guid memberId, string role) =>
        role == "Adult" || role == "Child" && CreatedByMemberId == memberId && ParticipantIds.Count == 1 && ParticipantIds.Contains(memberId);

    public bool IsCancelled => Status == CancelledStatus;

    /// <summary>True for a Moment or Range Plan (a Plan with a start time).</summary>
    public bool HasTime => Time.HasValue;

    /// <summary>Date, time, end date and end time as the API formats them (yyyy-MM-dd and HH:mm).</summary>
    public (string Date, string? Time, string? EndDate, string? EndTime) Format() => (
        Date.ToString("yyyy-MM-dd"),
        Time?.ToString("HH:mm"),
        EndDate?.ToString("yyyy-MM-dd"),
        EndTime?.ToString("HH:mm"));
}

public sealed record CalendarPlanOption(Guid Id, string Name);

public sealed record CalendarTimelineNoteRecord(Guid Id, string Text, DateOnly Date, DateTime CreatedAtUtc);

/// <summary>
/// A read-only entry imported from a member's external calendar, with an exclusive end.
/// All-day bounds are dates in the provider calendar, represented at UTC midnight.
/// </summary>
public sealed record ExternalCalendarEntryRecord(
    Guid Id,
    Guid MemberId,
    string Title,
    DateTime StartsAtUtc,
    DateTime? EndsAtUtc,
    bool IsAllDay,
    string Status,
    string? Location,
    string? OpenInProviderUrl,
    string? CalendarName,
    string? ProviderLabel)
{
    /// <summary>The title of an entry whose details its owner does not share.</summary>
    public const string BusyTitle = "Busy";
}
