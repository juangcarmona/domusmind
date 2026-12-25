using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.MealPlanning.Contracts;

namespace DomusMind.Modules.MealPlanning;

/// <summary>Runs the Meal Planning read use cases for other modules through the query dispatcher.</summary>
internal sealed class MealPlanQueries(IQueryDispatcher queries) : IMealPlanQueries
{
    public Task<GetMealPlanResponse> GetMealPlanByWeekAsync(Guid familyId, DateOnly weekStart, Guid requestedByUserId,
        CancellationToken cancellationToken) =>
        queries.Dispatch(new GetMealPlan.GetMealPlanQuery(null, familyId, weekStart, requestedByUserId), cancellationToken);
}
