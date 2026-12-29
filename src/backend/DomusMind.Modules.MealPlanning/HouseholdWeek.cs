using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.MealPlanning;

internal static class HouseholdWeek
{
    /// <summary>Refuses a week that does not start on the first day of the week of the household. Without a setting, it is Monday.</summary>
    internal static async Task RequireWeekStartAsync(this IHouseholdReader household, Guid familyId, DateOnly weekStart,
        CancellationToken cancellationToken)
    {
        var setting = (await household.GetSettingsAsync(familyId, cancellationToken))?.FirstDayOfWeek;
        var first = Enum.TryParse<DayOfWeek>(setting, ignoreCase: true, out var day) ? day : DayOfWeek.Monday;
        if (weekStart.DayOfWeek != first)
            throw new InvalidOperationException($"A meal plan starts on the first day of the week of the household, which is {first}.");
    }
}
