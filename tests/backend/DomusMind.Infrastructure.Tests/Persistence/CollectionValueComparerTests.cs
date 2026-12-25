using DomusMind.Domain.Family;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Domain.MealPlanning.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.MealPlanning.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DomusMind.Infrastructure.Tests.Persistence;

public sealed class CollectionValueComparerTests
{
    [Fact]
    public async Task RecipeCollectionUpdatesAreDetectedAndPersisted()
    {
        await using var db = CreateMealPlanningDbContext();
        await db.Database.EnsureCreatedAsync();

        var recipe = Recipe.Create(
            RecipeId.New(),
            FamilyId.New(),
            "Pasta",
            null,
            null,
            null,
            null,
            false,
            [MealType.Dinner],
            ["pasta"],
            DateTime.UtcNow);
        db.Add(recipe);
        await db.SaveChangesAsync();

        var originalUpdatedAt = recipe.UpdatedAtUtc;
        recipe.Update(
            recipe.Name,
            recipe.Description,
            recipe.PrepTimeMinutes,
            recipe.CookTimeMinutes,
            recipe.Servings,
            recipe.IsFavorite,
            [MealType.Lunch],
            ["quick"]);
        db.Entry(recipe).Property(x => x.UpdatedAtUtc).CurrentValue = originalUpdatedAt;

        db.ChangeTracker.DetectChanges();
        db.Entry(recipe).Property(x => x.AllowedMealTypes).IsModified.Should().BeTrue();
        db.Entry(recipe).Property(x => x.Tags).IsModified.Should().BeTrue();

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var saved = await db.Set<Recipe>().SingleAsync(x => x.Id == recipe.Id);
        saved.AllowedMealTypes.Should().Equal(MealType.Lunch);
        saved.Tags.Should().Equal("quick");
    }

    private static MealPlanningDbContext CreateMealPlanningDbContext()
    {
        var options = new DbContextOptionsBuilder<MealPlanningDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Throw(CoreEventId.CollectionWithoutComparer))
            .Options;

        return new MealPlanningDbContext(options);
    }

    private static DomusMindDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<DomusMindDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Throw(CoreEventId.CollectionWithoutComparer))
            .Options;

        return new DomusMindDbContext(options);
    }
}
