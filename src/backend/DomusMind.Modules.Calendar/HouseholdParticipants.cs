using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Calendar;

internal static class HouseholdParticipants
{
    /// <summary>Refuses somebody who does not belong to the household of the Plan. A pet can take part.</summary>
    internal static async Task RequireParticipantsAsync(this IHouseholdReader household, Guid familyId, IEnumerable<Guid> people,
        CancellationToken cancellationToken)
    {
        foreach (var person in people)
            if (!await household.HasMemberAsync(familyId, person, cancellationToken))
                throw new CalendarException(CalendarErrorCode.InvalidInput, "Only members of the household can take part in a Plan.");
    }
}
