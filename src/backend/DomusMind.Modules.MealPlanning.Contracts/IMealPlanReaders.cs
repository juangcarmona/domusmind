namespace DomusMind.Modules.MealPlanning.Contracts;

/// <summary>The week a meal plan covers, for a list that links to it.</summary>
public interface IMealPlanWeekReader
{
    Task<DateOnly?> FindWeekStartAsync(Guid familyId, Guid mealPlanId, CancellationToken cancellationToken);
}

/// <summary>The household meal plan slots of one week, for the shared Agenda read by Telegram.</summary>
public interface IMealPlanAgendaReader
{
    Task<MealPlansForAgendaResponse> ReadAsync(Guid familyId, DateOnly weekStart, CancellationToken cancellationToken);
}

/// <summary>Meal plan reads that other modules (for example the MCP read tools) request from Meal Planning.</summary>
public interface IMealPlanQueries
{
    /// <summary>Returns the meal plan of a family week, or none; denies a user outside the family.</summary>
    Task<GetMealPlanResponse> GetMealPlanByWeekAsync(Guid familyId, DateOnly weekStart, Guid requestedByUserId,
        CancellationToken cancellationToken);
}
