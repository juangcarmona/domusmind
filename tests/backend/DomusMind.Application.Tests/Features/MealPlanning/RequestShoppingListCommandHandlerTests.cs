using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Domain.MealPlanning.ValueObjects;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.MealPlanning;
using DomusMind.Modules.MealPlanning.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.MealPlanning;

public sealed class RequestShoppingListCommandHandlerTests
{
    [Fact]
    public async Task Handle_WhenAccessIsDenied_DoesNotMutateTheMealPlanOrCreateEvents()
    {
        await using var db = CreateDb();
        var (plan, _, familyId) = await SeedPlanWithRecipe(db);
        var handler = new RequestShoppingList.RequestShoppingListCommandHandler(
            db,
            new SavingEventLogWriter(db),
            new StubMealPlanningAuthService { CanAccess = false },
            new DomusMind.Application.Tests.Features.Tasks.StubHouseholdReader(), new FixedItemCounter());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => handler.Handle(
            new RequestShoppingList.RequestShoppingListCommand(plan.Id.Value, familyId.Value, null, Guid.NewGuid()),
            CancellationToken.None));

        Assert.Equal(0, (await db.Set<MealPlan>().SingleAsync(item => item.Id == plan.Id)).ShoppingListVersion);
    }

    private static async Task<(MealPlan Plan, IReadOnlyList<Recipe> Recipes, FamilyId FamilyId)> SeedPlanWithRecipe(
        MealPlanningDbContext db)
    {
        var now = DateTime.UtcNow;
        var familyId = FamilyId.New();
        var firstRecipeId = RecipeId.New();
        var firstRecipe = Recipe.Create(firstRecipeId, familyId, "Pasta", null, null, null, null, false, null, null, now);
        firstRecipe.AddIngredient(Ingredient.Create(IngredientId.New(), "Flour", firstRecipeId, 500, "g", now));
        firstRecipe.AddIngredient(Ingredient.Create(IngredientId.New(), "Sugar", firstRecipeId, 2, "tbsp", now));
        var secondRecipeId = RecipeId.New();
        var secondRecipe = Recipe.Create(secondRecipeId, familyId, "Bread", null, null, null, null, false, null, null, now);
        secondRecipe.AddIngredient(Ingredient.Create(IngredientId.New(), "flour", secondRecipeId, 1, "G", now));

        var plan = MealPlan.Create(MealPlanId.New(), familyId, new DateOnly(2026, 10, 12), true, now);
        plan.UpdateSlot(
            DomusMind.Domain.MealPlanning.Enums.DayOfWeek.Monday,
            MealType.Dinner,
            MealSourceType.Recipe,
            firstRecipeId,
            freeText: null,
            notes: null,
            isOptional: false,
            isLocked: false,
            now);
        plan.UpdateSlot(
            DomusMind.Domain.MealPlanning.Enums.DayOfWeek.Tuesday,
            MealType.Dinner,
            MealSourceType.Recipe,
            secondRecipeId,
            freeText: null,
            notes: null,
            isOptional: false,
            isLocked: false,
            now);
        firstRecipe.ClearDomainEvents();
        secondRecipe.ClearDomainEvents();
        plan.ClearDomainEvents();
        db.Set<Recipe>().AddRange(firstRecipe, secondRecipe);
        db.Set<MealPlan>().Add(plan);
        await db.SaveChangesAsync();
        return (plan, [firstRecipe, secondRecipe], familyId);
    }

    private static MealPlanningDbContext CreateDb()
        => new(new DbContextOptionsBuilder<MealPlanningDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private sealed class FixedItemCounter : IListItemCountReader
    {
        public Task<int> CountAsync(Guid listId, CancellationToken cancellationToken) => Task.FromResult(0);
    }
}
