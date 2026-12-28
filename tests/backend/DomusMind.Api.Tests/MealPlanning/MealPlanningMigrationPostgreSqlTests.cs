using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Domain.MealPlanning.ValueObjects;
using DomusMind.Infrastructure.Events;
using DomusMind.Modules.MealPlanning.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DomusMind.Api.Tests.MealPlanning;

public sealed class MealPlanningMigrationPostgreSqlTests
{
    private static readonly string[] Tables =
        ["meal_plans", "meal_slots", "recipes", "ingredients", "weekly_templates", "meal_slot_templates"];

    /// <summary>A new meal plan holds one slot for each of seven days and five meal types.</summary>
    private static long Expected(string table) => table == "meal_slots" ? 35 : 1;

    private sealed class FailingParticipant(MealPlanningEventCommitParticipant inner) : IEventLogCommitParticipant
    {
        public bool Owns(IAggregateRoot aggregate) => inner.Owns(aggregate);

        public async Task SaveAsync(System.Data.Common.DbConnection connection,
            System.Data.Common.DbTransaction transaction, CancellationToken cancellationToken)
        {
            await inner.SaveAsync(connection, transaction, cancellationToken);
            throw new InvalidOperationException("Synthetic failure after module save.");
        }
    }

    [Fact]
    public async Task Up_and_down_keep_rows_constraints_and_indexes_of_all_six_tables()
    {
        await using var database = await MealPlanningPostgreSqlDatabase.CreateAsync(migrateModule: false);
        foreach (var table in Tables)
            (await database.CountAsync($"SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_name = '{table}'"))
                .Should().Be(1, $"the core migrations left public.{table} in place");

        var family = FamilyId.New();
        var now = DateTime.UtcNow;
        var plan = MealPlan.Create(MealPlanId.New(), family, new DateOnly(2026, 10, 12), true, now);
        plan.UpdateSlot(DomusMind.Domain.MealPlanning.Enums.DayOfWeek.Monday, MealType.Dinner, MealSourceType.FreeText,
            null, "Synthetic soup", null, false, false, now);
        var recipe = NewRecipe("Synthetic recipe");
        recipe.AddIngredient(Ingredient.Create(IngredientId.New(), "Synthetic flour", recipe.Id, 500, "g", now));
        var template = WeeklyTemplate.Create(WeeklyTemplateId.New(), family, "Synthetic template", now);
        template.AddSlotTemplate(MealSlotTemplate.Create(MealSlotTemplateId.New(),
            DomusMind.Domain.MealPlanning.Enums.DayOfWeek.Monday, MealType.Dinner, template.Id,
            MealSourceType.FreeText, null, "Synthetic soup", null, false, false, now));

        await using var module = MealPlanningPostgreSqlDatabase.CreateModule(database.ConnectionString);
        await module.Database.MigrateAsync();
        module.Set<MealPlan>().Add(plan);
        module.Set<Recipe>().Add(recipe);
        module.Set<WeeklyTemplate>().Add(template);
        await module.SaveChangesAsync();
        foreach (var table in Tables)
            (await database.CountAsync($"SELECT count(*) FROM mealplanning.{table}")).Should().Be(Expected(table));

        await module.GetService<IMigrator>().MigrateAsync("0");
        foreach (var table in Tables)
        {
            (await database.CountAsync($"SELECT count(*) FROM public.{table}")).Should().Be(Expected(table));
            (await database.CountAsync($"SELECT count(*) FROM information_schema.tables WHERE table_schema = 'mealplanning' AND table_name = '{table}'"))
                .Should().Be(0);
        }
        (await database.CountAsync("SELECT count(*) FROM pg_constraint WHERE conrelid = 'public.meal_slots'::regclass AND contype = 'f'"))
            .Should().Be(1);

        module.ChangeTracker.Clear();
        await module.GetService<IMigrator>().MigrateAsync();
        foreach (var table in Tables)
        {
            (await database.CountAsync($"SELECT count(*) FROM mealplanning.{table}")).Should().Be(Expected(table));
            (await database.CountAsync($"SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_name = '{table}'"))
                .Should().Be(0, $"public.{table} moved to the module schema");
        }
        (await database.CountAsync("SELECT count(*) FROM mealplanning.\"__EFMigrationsHistory\"")).Should().Be(1);
        (await database.CountAsync("SELECT count(*) FROM pg_constraint WHERE connamespace = 'mealplanning'::regnamespace AND contype = 'f'"))
            .Should().Be(3, "slots, ingredients and slot templates keep their foreign keys");
        (await database.CountAsync("SELECT count(*) FROM pg_indexes WHERE schemaname = 'mealplanning' AND indexname IN ('ix_meal_plans_family_id_week_start', 'ix_recipes_family_id_name')"))
            .Should().Be(2);

        var read = await module.Set<MealPlan>().AsNoTracking().Include(item => item.MealSlots).SingleAsync();
        read.Id.Should().Be(plan.Id);
        read.MealSlots.Should().HaveCount(35).And.ContainSingle(slot => slot.FreeText == "Synthetic soup");
        (await module.Set<Recipe>().AsNoTracking().Include(item => item.Ingredients).SingleAsync())
            .Ingredients.Should().ContainSingle(item => item.Name == "Synthetic flour");
        (await module.Set<WeeklyTemplate>().AsNoTracking().Include(item => item.MealSlotTemplates).SingleAsync())
            .MealSlotTemplates.Should().ContainSingle();
    }

    [Fact]
    public async Task Module_rows_and_core_event_log_commit_or_roll_back_together()
    {
        await using var database = await MealPlanningPostgreSqlDatabase.CreateAsync(migrateModule: true);

        await WriteRecipeAsync(database.ConnectionString, fail: false);
        (await database.CountAsync("SELECT count(*) FROM mealplanning.recipes")).Should().Be(1);
        (await database.CountAsync("SELECT count(*) FROM public.event_log WHERE \"AggregateType\" = 'Recipe'")).Should().Be(1);

        var write = () => WriteRecipeAsync(database.ConnectionString, fail: true);
        await write.Should().ThrowAsync<InvalidOperationException>();
        (await database.CountAsync("SELECT count(*) FROM mealplanning.recipes")).Should().Be(1);
        (await database.CountAsync("SELECT count(*) FROM public.event_log WHERE \"AggregateType\" = 'Recipe'")).Should().Be(1);
    }

    [Fact]
    public async Task One_scope_can_commit_two_units_of_work_through_the_participant()
    {
        await using var database = await MealPlanningPostgreSqlDatabase.CreateAsync(migrateModule: true);
        await using var core = MealPlanningPostgreSqlDatabase.CreateCore(database.ConnectionString);
        await using var module = MealPlanningPostgreSqlDatabase.CreateModule(database.ConnectionString);
        var writer = new EventLogWriter(core, participants: [new MealPlanningEventCommitParticipant(module)]);

        for (var index = 0; index < 2; index++)
        {
            var recipe = NewRecipe($"Synthetic recipe {index}");
            module.Set<Recipe>().Add(recipe);
            await writer.WriteAsync([recipe]);
        }

        (await database.CountAsync("SELECT count(*) FROM mealplanning.recipes")).Should().Be(2);
        (await database.CountAsync("SELECT count(*) FROM public.event_log WHERE \"AggregateType\" = 'Recipe'")).Should().Be(2);
    }

    private static Recipe NewRecipe(string name) =>
        Recipe.Create(RecipeId.New(), FamilyId.New(), name, null, null, null, null, false, [MealType.Dinner], null,
            DateTime.UtcNow);

    private static async Task WriteRecipeAsync(string connectionString, bool fail)
    {
        await using var core = MealPlanningPostgreSqlDatabase.CreateCore(connectionString);
        await using var module = MealPlanningPostgreSqlDatabase.CreateModule(connectionString);
        var recipe = NewRecipe($"Synthetic recipe {Guid.NewGuid():N}");
        module.Set<Recipe>().Add(recipe);
        var participant = new MealPlanningEventCommitParticipant(module);
        IEventLogCommitParticipant selected = fail ? new FailingParticipant(participant) : participant;
        await new EventLogWriter(core, participants: [selected]).WriteAsync([recipe]);
    }
}
