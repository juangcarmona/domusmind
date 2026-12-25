using DomusMind.Modules.MealPlanning.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.MealPlanning;

public sealed class MealPlanningDbContextModelTests
{
    [Fact]
    public void Module_context_maps_only_its_schema_and_the_six_tables()
    {
        using var db = new MealPlanningDbContext(MealPlanningPersistence.Options("Host=localhost;Database=model_only"));
        var tables = db.Model.GetEntityTypes().ToArray();

        tables.Select(type => type.GetSchema()).Should().NotBeEmpty()
            .And.OnlyContain(schema => schema == MealPlanningDbContext.Schema);
        tables.Select(type => type.GetTableName()).Should().BeEquivalentTo(
            "meal_plans", "meal_slots", "recipes", "ingredients", "weekly_templates", "meal_slot_templates");
    }
}
