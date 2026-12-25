using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Domain.MealPlanning.ValueObjects;
using DomusMind.Modules.MealPlanning.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.MealPlanning;

public sealed class ShoppingListSourceReader(IDomusMindDbContext db) : IShoppingListSourceReader
{
    public async Task<IReadOnlyList<ShoppingListIngredient>> GetIngredientsAsync(Guid mealPlanId, Guid familyId,
        CancellationToken cancellationToken)
    {
        var plan = await db.Set<MealPlan>().Include(x => x.MealSlots)
            .FirstOrDefaultAsync(x => x.Id == MealPlanId.From(mealPlanId), cancellationToken)
            ?? throw new InvalidOperationException($"Meal plan '{mealPlanId}' not found.");
        if (plan.FamilyId.Value != familyId)
            throw new InvalidOperationException("Meal plan does not belong to the event's family.");

        var servingsByRecipe = plan.MealSlots
            .Where(slot => slot.MealSourceType == MealSourceType.Recipe && slot.RecipeId.HasValue)
            .GroupBy(slot => slot.RecipeId!.Value)
            .ToDictionary(group => group.Key, group => group.Count());
        var recipeIds = servingsByRecipe.Keys.ToArray();
        if (recipeIds.Length == 0)
            throw new InvalidOperationException("Cannot derive a shopping list: no recipe slots are assigned.");

        var recipes = await db.Set<Recipe>().Include(x => x.Ingredients).AsNoTracking()
            .Where(x => recipeIds.Contains(x.Id)).ToListAsync(cancellationToken);
        return recipes.SelectMany(recipe => recipe.Ingredients.Select(ingredient => new
            {
                ingredient.Name,
                ingredient.Unit,
                Quantity = ingredient.Quantity * servingsByRecipe[recipe.Id]
            }))
            .GroupBy(ingredient => (ingredient.Name.ToLowerInvariant(),
                (ingredient.Unit ?? string.Empty).ToLowerInvariant()))
            .Select(group => new ShoppingListIngredient(group.First().Name, group.First().Unit,
                group.Any(x => x.Quantity.HasValue)
                    ? group.Where(x => x.Quantity.HasValue).Sum(x => x.Quantity!.Value)
                    : null))
            .ToArray();
    }
}
