namespace DomusMind.Modules.Calendar.Contracts;

/// <summary>Reads Calendar Plans and Timeline Notes for other modules. Calendar tables are never read through another context.</summary>
public interface ICalendarPlanReader
{
    /// <summary>Every Plan of the household, any status, ordered by date and time.</summary>
    Task<IReadOnlyList<CalendarPlanRecord>> GetPlansAsync(Guid familyId, CancellationToken cancellationToken);

    /// <summary>Plans that are not cancelled and overlap [start, endExclusive).</summary>
    Task<IReadOnlyList<CalendarPlanRecord>> GetActivePlansOverlappingAsync(Guid familyId, DateOnly start,
        DateOnly endExclusive, CancellationToken cancellationToken);

    /// <summary>The Plan of that household with that id, any status, or null.</summary>
    Task<CalendarPlanRecord?> FindAsync(Guid familyId, Guid planId, CancellationToken cancellationToken);

    /// <summary>The Plan with that id wherever it belongs, or null; the caller checks its household.</summary>
    Task<CalendarPlanRecord?> FindAnyAsync(Guid planId, CancellationToken cancellationToken);

    /// <summary>True when the household has that Plan and it is not cancelled.</summary>
    Task<bool> IsActiveAsync(Guid familyId, Guid planId, CancellationToken cancellationToken);

    /// <summary>Scheduled Plans overlapping [from, to], optionally limited to the given ids, ordered by date, time and id; at most take rows.</summary>
    Task<IReadOnlyList<CalendarPlanRecord>> GetScheduledAsync(Guid familyId, IReadOnlyCollection<Guid>? onlyIds,
        DateOnly from, DateOnly to, int take, CancellationToken cancellationToken);

    /// <summary>Scheduled Plans as named options, ordered by date and id; at most take rows.</summary>
    Task<IReadOnlyList<CalendarPlanOption>> GetScheduledOptionsAsync(Guid familyId, int take,
        CancellationToken cancellationToken);

    /// <summary>The subset of ids that are Plans of the household, any status.</summary>
    Task<IReadOnlyCollection<Guid>> GetExistingIdsAsync(Guid familyId, IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken);

    /// <summary>Scheduled Plans of the member or the whole household with a start and an end that contain the instant (date, time), earliest first.</summary>
    Task<IReadOnlyList<CalendarPlanRecord>> GetContainingPlansAsync(Guid familyId, Guid memberId, DateOnly date, TimeOnly time,
        CancellationToken cancellationToken);

    /// <summary>Timeline Notes of one day, oldest first; at most take rows.</summary>
    Task<IReadOnlyList<CalendarTimelineNoteRecord>> GetNotesAsync(Guid familyId, DateOnly day, int take,
        CancellationToken cancellationToken);
}
