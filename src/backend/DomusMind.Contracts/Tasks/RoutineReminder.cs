namespace DomusMind.Contracts.Tasks;

/// <summary>One positive lead time or one clock time relative to each occurrence.</summary>
public sealed record RoutineReminder(int? MinutesBefore = null, TimeOnly? At = null, bool PreviousDay = false, bool AtItsOwnTime = false,
    DateOnly? OwnTimeDate = null)
{
    public bool OverridesQuietHoursOn(DateOnly date) => AtItsOwnTime && OwnTimeDate == date;
}
