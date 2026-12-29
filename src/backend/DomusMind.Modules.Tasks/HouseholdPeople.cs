using DomusMind.Domain.Family;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Tasks.Contracts;

namespace DomusMind.Modules.Tasks;

internal static class HouseholdPeople
{
    /// <summary>Refuses a person who does not belong to the household of the task or routine.</summary>
    internal static async Task RequireMembersAsync(this IHouseholdReader household, FamilyId family, IEnumerable<Guid> people,
        CancellationToken cancellationToken)
    {
        foreach (var person in people)
            if (!await household.HasMemberAsync(family.Value, person, cancellationToken))
                throw new TasksException(TasksErrorCode.InvalidInput, "The person does not belong to this household.");
    }

    /// <summary>The current day in the time zone of the household.</summary>
    internal static async Task<DateOnly> TodayAsync(this IHouseholdReader household, FamilyId family, CancellationToken cancellationToken)
    {
        var id = (await household.GetSettingsAsync(family.Value, cancellationToken))?.TimeZoneId;
        return DateOnly.FromDateTime(id is not null && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone)
            ? TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone)
            : DateTime.UtcNow);
    }
}
