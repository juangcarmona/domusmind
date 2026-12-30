using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Calendar;

/// <summary>Who may create and change a Plan: an adult, for anybody; a child, only the Plans that they created for themselves.</summary>
internal static class PlanPermissions
{
    private const string Child = "Child";

    internal static bool MayChange(HouseholdMember? person, CalendarEvent plan) =>
        person is not null && (person.Role != Child || plan.CreatedByMemberId == MemberId.From(person.Id));

    /// <summary>The person who creates the Plan. Refuses a child who plans for anybody else, or for nobody in particular.</summary>
    internal static async Task<HouseholdMember> RequirePlannerAsync(this IHouseholdReader household, Guid familyId, Guid userId,
        IReadOnlyCollection<Guid> participants, CancellationToken cancellationToken)
    {
        var person = await household.FindMemberByAccountAsync(familyId, userId, cancellationToken);
        if (person is null || person.Role == Child && !(participants.Count == 1 && participants.Contains(person.Id)))
            throw new CalendarException(CalendarErrorCode.AccessDenied, "A child can create Plans only for themselves. An adult can do it.");
        return person;
    }

    internal static async Task<HouseholdMember> RequireMayChangeAsync(this IHouseholdReader household, CalendarEvent plan, Guid userId, CancellationToken cancellationToken)
    {
        var person = await household.FindMemberByAccountAsync(plan.FamilyId.Value, userId, cancellationToken);
        if (!MayChange(person, plan))
            throw new CalendarException(CalendarErrorCode.AccessDenied, "A child can change only the Plans that they created for themselves. An adult can do it.");
        return person!;
    }

    /// <summary>Only an adult decides that a reminder is sent in the quiet hours of the household.</summary>
    internal static void RequireAdultForOwnTime(HouseholdMember person, bool atItsOwnTime)
    {
        if (atItsOwnTime && person.Role == Child)
            throw new CalendarException(CalendarErrorCode.AccessDenied, "Only an adult can send a reminder in quiet hours. Choose another time.");
    }

    /// <summary>The Plan of a child stays only for them: they do not add somebody else, and they do not leave it for nobody in particular.</summary>
    internal static async Task RequireMayChangeParticipantAsync(this IHouseholdReader household, CalendarEvent plan, Guid userId, Guid participant,
        bool joins, CancellationToken cancellationToken)
    {
        var person = await household.RequireMayChangeAsync(plan, userId, cancellationToken);
        if (person.Role == Child && joins != (participant == person.Id))
            throw new CalendarException(CalendarErrorCode.AccessDenied, "A child can plan only for themselves. An adult can do it.");
    }
}
