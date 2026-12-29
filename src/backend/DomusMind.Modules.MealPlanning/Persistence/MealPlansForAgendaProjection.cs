using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Domain.MealPlanning.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.MealPlanning.Persistence;

internal static class MealPlansForAgendaProjection
{
    internal static async Task<MealPlansForAgendaResponse> ReadAsync(MealPlanningDbContext db, FamilyId familyId,
        DateOnly weekStart, CancellationToken cancellationToken)
    {
        // The Agenda asks for seven days, and the plans of the household can start on another day of the week.
        var weekEnd = weekStart.AddDays(6);
        var plans = await db.Set<MealPlan>()
            .Include(mp => mp.MealSlots)
            .AsNoTracking()
            .Where(mp => mp.FamilyId == familyId && mp.WeekStart > weekStart.AddDays(-7) && mp.WeekStart <= weekEnd)
            .ToListAsync(cancellationToken);
        var planned = plans.SelectMany(plan => plan.MealSlots.Select(slot => (Date: plan.DateOf(slot.DayOfWeek), Slot: slot)))
            .Where(entry => entry.Date >= weekStart && entry.Date <= weekEnd)
            .OrderBy(entry => entry.Date).ThenBy(entry => (int)entry.Slot.MealType).Select(entry => entry.Slot).ToList();

        // Resolve recipe names for labeled slots
        var recipeIds = planned
            .Where(s => s.MealSourceType == MealSourceType.Recipe && s.RecipeId.HasValue)
            .Select(s => s.RecipeId!.Value)
            .Distinct()
            .ToList();

        Dictionary<RecipeId, string> recipeNames = [];
        if (recipeIds.Count > 0)
        {
            recipeNames = await db.Set<Recipe>()
                .AsNoTracking()
                .Where(r => r.FamilyId == familyId && recipeIds.Contains(r.Id))
                .Select(r => new { r.Id, r.Name })
                .ToDictionaryAsync(r => r.Id, r => r.Name, cancellationToken);
        }

        // Return only slots that have content (exclude fully unplanned/empty with no notes)
        var slots = planned
            .Where(s => s.MealSourceType != MealSourceType.Unplanned || !string.IsNullOrWhiteSpace(s.Notes))
            .Select(s =>
            {
                string? label = s.MealSourceType switch
                {
                    MealSourceType.Recipe when s.RecipeId.HasValue =>
                        recipeNames.TryGetValue(s.RecipeId.Value, out var name) ? name : null,
                    MealSourceType.FreeText => s.FreeText,
                    MealSourceType.Leftovers => "Leftovers",
                    MealSourceType.External => "External",
                    _ => null
                };

                return new MealPlanAgendaSlot(
                    s.DayOfWeek.ToString(),
                    s.MealType.ToString(),
                    s.MealSourceType.ToString(),
                    label,
                    s.Notes,
                    s.IsOptional);
            })
            .ToList();

        return new MealPlansForAgendaResponse(slots);
    }
}
