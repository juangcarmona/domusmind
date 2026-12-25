namespace DomusMind.Modules.Calendar;

/// <summary>Household facts Calendar needs from the Family module, which has not moved yet. The host implements it.</summary>
public interface ICalendarHouseholdReader
{
    /// <summary>The members of the household with their names, or null when the household does not exist.</summary>
    Task<IReadOnlyList<CalendarHouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken);

    Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken);
}

public sealed record CalendarHouseholdMember(Guid Id, string Name);
