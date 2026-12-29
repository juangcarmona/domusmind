using System.Net;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Modules.MealPlanning.Contracts;
using FluentAssertions;
using static DomusMind.Api.Tests.MealPlanning.Behaviours.MealsHousehold;

namespace DomusMind.Api.Tests.MealPlanning.Behaviours;

/// <summary>
/// The meal plan of a week through the API of the composed application, on PostgreSQL. Each test checks a Structured Behaviour,
/// from its Given to every outcome of its Then, and the file cites it from a sidecar.
/// </summary>
[Collection(ComposedAppCollection.Name)]
public sealed class MealPlanBehaviours(ComposedApp app)
{
    private static readonly string[] Meals = ["Breakfast", "MidMorningSnack", "Lunch", "AfternoonSnack", "Dinner"];

    [Fact]
    public async Task A_new_plan_is_a_Draft_with_every_slot_of_the_week_Unplanned()
    {
        var home = await CreateAsync(app);

        var id = (await home.PlanAsync(Week)).Id;

        var plan = await home.OpenPlanAsync(id);
        (plan.Status, plan.WeekStart, plan.WeekEnd).Should().Be(("Draft", Week, Week.AddDays(6)));
        plan.Slots.Should().HaveCount(35).And.OnlyContain(slot => slot.MealSourceType == "Unplanned");
        plan.Slots.Select(slot => (slot.DayOfWeek, slot.MealType)).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task A_plan_starts_on_the_first_day_of_the_week_of_the_household()
    {
        var home = await CreateAsync(app);
        await home.StartWeekOnAsync("Sunday");
        var template = await home.TemplateAsync("Standard week");

        await IsRefusedAsync(home.SendPlanAsync(Week));
        await IsRefusedAsync(home.CopyAsync(Week));
        await IsRefusedAsync(home.ApplyAsync(template, Week));

        var sunday = Week.AddDays(-1);
        var plan = await home.PlanAsync(sunday);
        (plan.WeekStart, plan.WeekEnd).Should().Be((sunday, Week.AddDays(5)));
        (await home.FindWeekAsync(Week)).Should().BeNull();
    }

    [Fact]
    public async Task A_week_that_has_a_plan_keeps_it()
    {
        var home = await CreateAsync(app);
        var first = await home.PlanAsync(Week);

        var second = await home.PlanAsync(Week);

        first.AlreadyExisted.Should().BeFalse();
        (second.Id, second.AlreadyExisted).Should().Be((first.Id, true));
        (await home.FindWeekAsync(Week))!.PlanId.Should().Be(first.Id);
    }

    [Theory]
    [InlineData("Monday", 0)]
    [InlineData("Sunday", -1)]
    public async Task The_week_is_shown_from_its_first_day_and_by_meal_with_the_gaps(string firstDay, int offset)
    {
        var home = await CreateAsync(app);
        await home.StartWeekOnAsync(firstDay);
        var start = Week.AddDays(offset);
        await home.ActivePlanAsync(start);

        var plan = (await home.FindWeekAsync(start))!;

        plan.Status.Should().Be("Active");
        plan.Slots.Select(slot => (slot.DayOfWeek, slot.MealType)).Should().Equal(
            from day in Enumerable.Range(0, 7) from meal in Meals select (start.AddDays(day).DayOfWeek.ToString(), meal));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_recipe_is_assigned_to_a_slot_of_a_Draft_or_Active_plan_and_shows_its_details(bool active)
    {
        var home = await CreateAsync(app);
        var recipe = await home.RecipeAsync("Lentil soup");
        var plan = active ? await home.ActivePlanAsync(Week) : (await home.PlanAsync(Week)).Id;

        await SucceedsAsync(home.AssignRecipeAsync(plan, "Tuesday", "Dinner", recipe));

        var slot = await home.SlotAsync(plan, "Tuesday", "Dinner");
        slot.MealSourceType.Should().Be("Recipe");
        slot.Recipe!.RecipeId.Should().Be(recipe);
        (slot.Recipe.Name, slot.Recipe.Servings, slot.Recipe.PrepTimeMinutes, slot.Recipe.TotalTimeMinutes).Should().Be(("Lentil soup", 4, 15, 45));
        (await home.OpenPlanAsync(plan)).Slots.Should().HaveCount(35).And.ContainSingle(other => other.MealSourceType != "Unplanned");
    }

    [Fact]
    public async Task A_slot_holds_only_the_content_of_its_source()
    {
        var home = await CreateAsync(app);
        var plan = (await home.PlanAsync(Week)).Id;
        var recipe = await home.RecipeAsync("Lasagne");
        var foreign = await (await CreateAsync(app)).RecipeAsync("Pizza");
        await SucceedsAsync(home.AssignRecipeAsync(plan, "Friday", "Dinner", recipe));

        await IsRefusedAsync(home.AssignAsync(plan, "Friday", "Dinner", new("Recipe")));
        await IsRefusedAsync(home.AssignAsync(plan, "Friday", "Dinner", new("FreeText", FreeText: " ")));
        await IsRefusedAsync(home.AssignRecipeAsync(plan, "Friday", "Dinner", foreign));
        (await home.SlotAsync(plan, "Friday", "Dinner")).Recipe!.RecipeId.Should().Be(recipe);

        await SucceedsAsync(home.AssignAsync(plan, "Friday", "Dinner", new("FreeText", recipe, "Sandwiches")));
        var written = await home.SlotAsync(plan, "Friday", "Dinner");
        (written.Recipe, written.FreeText).Should().Be((null, "Sandwiches"));

        await SucceedsAsync(home.AssignAsync(plan, "Friday", "Dinner", new("External", recipe, "Sandwiches")));
        var external = await home.SlotAsync(plan, "Friday", "Dinner");
        (external.MealSourceType, external.Recipe, external.FreeText).Should().Be(("External", null, null));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_cleared_slot_stays_in_the_week_without_content(bool withRecipe)
    {
        var home = await CreateAsync(app);
        var plan = (await home.PlanAsync(Week)).Id;
        await SucceedsAsync(withRecipe
            ? home.AssignRecipeAsync(plan, "Monday", "Lunch", await home.RecipeAsync("Risotto"))
            : home.AssignAsync(plan, "Monday", "Lunch", new("FreeText", FreeText: "Leftover rice")));

        await SucceedsAsync(home.AssignAsync(plan, "Monday", "Lunch", new("Unplanned")));

        var slot = await home.SlotAsync(plan, "Monday", "Lunch");
        (slot.MealSourceType, slot.Recipe, slot.FreeText).Should().Be(("Unplanned", null, null));
        (await home.OpenPlanAsync(plan)).Slots.Should().HaveCount(35);
    }

    [Fact]
    public async Task A_locked_slot_changes_only_when_the_same_change_unlocks_it()
    {
        var home = await CreateAsync(app);
        var plan = (await home.PlanAsync(Week)).Id;
        await SucceedsAsync(home.AssignAsync(plan, "Monday", "Breakfast", new("FreeText", FreeText: "Porridge", IsLocked: true)));

        await IsRefusedAsync(home.AssignAsync(plan, "Monday", "Breakfast", new("FreeText", FreeText: "Toast")));
        await IsRefusedAsync(home.AssignAsync(plan, "Monday", "Breakfast", new("Unplanned", IsLocked: true)));
        var locked = await home.SlotAsync(plan, "Monday", "Breakfast");
        (locked.FreeText, locked.IsLocked).Should().Be(("Porridge", true));

        await SucceedsAsync(home.AssignAsync(plan, "Monday", "Breakfast", new("FreeText", FreeText: "Toast", IsLocked: false)));
        var unlocked = await home.SlotAsync(plan, "Monday", "Breakfast");
        (unlocked.FreeText, unlocked.IsLocked).Should().Be(("Toast", false));
    }

    [Fact]
    public async Task Any_person_of_the_household_activates_and_finishes_the_week_and_nobody_else()
    {
        var home = await CreateAsync(app);
        var other = await CreateAsync(app);
        var plan = (await home.PlanAsync(Week)).Id;

        await IsRefusedAsync(home.FinishAsync(plan));
        await IsRefusedAsync(other.ActivateAsync(plan), HttpStatusCode.Forbidden);
        (await home.OpenPlanAsync(plan)).Status.Should().Be("Draft");

        await SucceedsAsync(home.Home.Adult.Client.PostAsync($"/api/meal-plans/{plan}/activate", null));
        await IsRefusedAsync(home.ActivateAsync(plan));
        await IsRefusedAsync(other.FinishAsync(plan), HttpStatusCode.Forbidden);
        var active = (await home.FindWeekAsync(Week))!;
        (active.PlanId, active.Status).Should().Be((plan, "Active"));

        await SucceedsAsync(home.Home.Adult.Client.PostAsync($"/api/meal-plans/{plan}/finish", null));
        (await home.OpenPlanAsync(plan)).Status.Should().Be("Completed");
    }

    [Fact]
    public async Task A_Completed_plan_keeps_its_content_refuses_every_change_and_does_not_reopen()
    {
        var home = await CreateAsync(app);
        var recipe = await home.RecipeAsync("Paella", null, new IngredientRequest("Rice", 400, "g"));
        var plan = await home.ActivePlanAsync(Week);
        await SucceedsAsync(home.AssignRecipeAsync(plan, "Sunday", "Lunch", recipe));
        await SucceedsAsync(home.FinishAsync(plan));

        await IsRefusedAsync(home.AssignAsync(plan, "Sunday", "Lunch", new("Unplanned")));
        await IsRefusedAsync(home.AssignAsync(plan, "Monday", "Lunch", new("External")));
        await IsRefusedAsync(home.RequestShoppingAsync(plan));
        await IsRefusedAsync(home.ActivateAsync(plan));
        await IsRefusedAsync(home.FinishAsync(plan));

        var finished = await home.OpenPlanAsync(plan);
        (finished.Status, finished.ShoppingListId).Should().Be(("Completed", null));
        finished.Slots.Should().ContainSingle(slot => slot.MealSourceType != "Unplanned").Which.Recipe!.Name.Should().Be("Paella");
    }

    [Fact]
    public async Task A_plan_whose_week_ended_stays_Active_until_someone_finishes_it()
    {
        var home = await CreateAsync(app);
        var lastYear = new DateOnly(2020, 3, 9);

        var plan = await home.ActivePlanAsync(lastYear);

        (await home.FindWeekAsync(lastYear))!.Status.Should().Be("Active");
        await SucceedsAsync(home.AssignAsync(plan, "Monday", "Dinner", new("Leftovers")));
    }

    [Fact]
    public async Task Planning_meals_creates_no_task()
    {
        var home = await CreateAsync(app);
        var plan = await home.ActivePlanAsync(Week);

        await SucceedsAsync(home.AssignRecipeAsync(plan, "Sunday", "Lunch",
            await home.RecipeAsync("Roast chicken", null, new IngredientRequest("Chicken", 1, null))));
        await SucceedsAsync(home.RequestShoppingAsync(plan));

        (await home.TaskCountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task The_previous_week_is_copied_into_a_Draft_without_its_shopping_list()
    {
        var home = await CreateAsync(app);
        var recipe = await home.RecipeAsync("Lentil soup", null, new IngredientRequest("Lentils", 300, "g"));
        var source = await home.ActivePlanAsync(Week);
        await SucceedsAsync(home.AssignAsync(source, "Tuesday", "Dinner", new("Recipe", recipe, Notes: "Double portion", IsOptional: true, IsLocked: true)));
        await SucceedsAsync(home.AssignAsync(source, "Saturday", "Dinner", new("FreeText", FreeText: "Grandparents")));
        await SucceedsAsync(home.RequestShoppingAsync(source));

        var copy = await ReadAsync<CopyMealPlanFromPreviousWeekResponse>(home.CopyAsync(Week.AddDays(7)));

        var plan = await home.OpenPlanAsync(copy.MealPlanId!.Value);
        (plan.Status, plan.WeekStart, plan.ShoppingListId, plan.ShoppingListVersion).Should().Be(("Draft", Week.AddDays(7), null, 0));
        var original = await home.OpenPlanAsync(source);
        plan.Slots.Should().BeEquivalentTo(original.Slots, options => options.WithStrictOrdering());
        original.ShoppingListId.Should().NotBeNull();
        (await ReadAsync<CopyMealPlanFromPreviousWeekResponse>(home.CopyAsync(Week.AddDays(7)))).Should()
            .Match<CopyMealPlanFromPreviousWeekResponse>(again => again.AlreadyExisted && again.MealPlanId == plan.PlanId);
    }

    [Fact]
    public async Task Without_a_previous_plan_the_copy_says_so_and_the_week_can_still_start()
    {
        var home = await CreateAsync(app);

        var copy = await ReadAsync<CopyMealPlanFromPreviousWeekResponse>(home.CopyAsync(Week));

        (copy.Success, copy.ErrorCode, copy.MealPlanId).Should().Be((false, "NoPreviousPlan", null));
        (await home.FindWeekAsync(Week)).Should().BeNull();
        (await home.PlanAsync(Week)).AlreadyExisted.Should().BeFalse();
    }

    [Theory]
    [InlineData("Monday", 0)]
    [InlineData("Sunday", -1)]
    public async Task The_Agenda_shows_each_planned_meal_on_its_day_and_no_empty_slot(string firstDay, int offset)
    {
        var home = await CreateAsync(app);
        await home.StartWeekOnAsync(firstDay);
        var plan = (await home.PlanAsync(Week.AddDays(offset))).Id;
        await SucceedsAsync(home.AssignRecipeAsync(plan, "Tuesday", "Dinner", await home.RecipeAsync("Lentil soup")));
        await SucceedsAsync(home.AssignAsync(plan, "Thursday", "Lunch", new("Unplanned", Notes: "Ask at school")));
        await SucceedsAsync(home.AssignAsync(plan, "Sunday", "Lunch", new("External")));

        var monday = await home.AgendaAsync(Week);
        var sunday = await home.AgendaAsync(Week.AddDays(-1));

        var tuesday = monday.Single(slot => slot.DayOfWeek == "Tuesday");
        (tuesday.MealType, tuesday.MealSourceType, tuesday.Label).Should().Be(("Dinner", "Recipe", "Lentil soup"));
        monday.Select(slot => slot.DayOfWeek).Should().Equal(offset == 0 ? ["Tuesday", "Thursday", "Sunday"] : ["Tuesday", "Thursday"]);
        sunday.Select(slot => slot.DayOfWeek).Should().Equal(offset == 0 ? ["Tuesday", "Thursday"] : ["Sunday", "Tuesday", "Thursday"]);
    }
}
