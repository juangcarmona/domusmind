using DomusMind.Api.Tests.Guardrails;
using DomusMind.Modules.MealPlanning.Contracts;
using FluentAssertions;
using static DomusMind.Api.Tests.MealPlanning.Behaviours.MealsHousehold;

namespace DomusMind.Api.Tests.MealPlanning.Behaviours;

/// <summary>Weekly templates and the shopping list of a plan, through the API of the composed application, on PostgreSQL.</summary>
[Collection(ComposedAppCollection.Name)]
public sealed class MealReuseBehaviours(ComposedApp app)
{
    [Fact]
    public async Task A_template_fills_a_Draft_for_a_week_without_a_plan()
    {
        var home = await CreateAsync(app);
        var recipe = await home.RecipeAsync("Roast chicken");
        var template = await home.TemplateAsync("Standard week",
            new("Sunday", "Lunch", "Recipe", recipe, Notes: "Buy bread", IsLocked: true), new("Monday", "Breakfast", "FreeText", FreeText: "Porridge"));

        foreach (var week in new[] { Week, Week.AddDays(7) })
        {
            var applied = await ReadAsync<ApplyWeeklyTemplateResponse>(home.ApplyAsync(template, week));

            var plan = await home.OpenPlanAsync(applied.MealPlanId);
            (plan.Status, plan.WeekStart, plan.AppliedTemplateId).Should().Be(("Draft", week, template));
            plan.Slots.Should().HaveCount(35);
            var planned = plan.Slots.Where(slot => slot.MealSourceType != "Unplanned").ToArray();
            planned.Select(slot => (slot.DayOfWeek, slot.MealType, slot.FreeText, slot.Recipe?.Name, slot.Notes, slot.IsLocked)).Should().Equal(
                ("Monday", "Breakfast", "Porridge", null, null, false), ("Sunday", "Lunch", null, "Roast chicken", "Buy bread", true));
        }
    }

    [Fact]
    public async Task A_template_does_not_change_a_week_that_has_a_plan()
    {
        var home = await CreateAsync(app);
        var template = await home.TemplateAsync("Standard week", new TemplateSlotRequest("Monday", "Lunch", "External"));
        var plan = (await home.PlanAsync(Week)).Id;

        var applied = await ReadAsync<ApplyWeeklyTemplateResponse>(home.ApplyAsync(template, Week));

        (applied.MealPlanId, applied.AlreadyExisted).Should().Be((plan, true));
        var kept = await home.OpenPlanAsync(plan);
        kept.AppliedTemplateId.Should().BeNull();
        kept.Slots.Should().OnlyContain(slot => slot.MealSourceType == "Unplanned");
    }

    [Fact]
    public async Task A_template_with_a_deleted_recipe_creates_no_plan()
    {
        var home = await CreateAsync(app);
        var recipe = await home.RecipeAsync("Fish pie");
        var template = await home.TemplateAsync("Standard week", new TemplateSlotRequest("Friday", "Dinner", "Recipe", recipe));
        await SucceedsAsync(home.DeleteRecipeAsync(recipe));

        await IsRefusedAsync(home.ApplyAsync(template, Week));

        (await home.FindWeekAsync(Week)).Should().BeNull();
    }

    [Fact]
    public async Task A_household_has_one_template_for_each_name_and_each_template_one_entry_for_each_slot()
    {
        var home = await CreateAsync(app);
        var other = await CreateAsync(app);
        await home.TemplateAsync("Standard week");

        await IsRefusedAsync(home.SendTemplateAsync("Standard week"));
        await other.TemplateAsync("Standard week");

        TemplateSlotRequest lunch = new("Monday", "Lunch", "External");
        await IsRefusedAsync(home.SendTemplateAsync("School week", lunch, lunch));
        await IsRefusedAsync(home.SendTemplateAsync("School week", new TemplateSlotRequest("Monday", "Lunch", "FreeText")));
        await IsRefusedAsync(home.SendTemplateAsync("School week", new TemplateSlotRequest("Monday", "Lunch", "Recipe", Guid.NewGuid())));
        await home.TemplateAsync("School week", lunch);
    }

    [Fact]
    public async Task A_shopping_list_has_one_item_for_each_ingredient_and_unit()
    {
        var home = await CreateAsync(app);
        var bread = await home.RecipeAsync("Bread", null, new IngredientRequest("Flour", 500, "g"), new IngredientRequest("Salt", null, null));
        var pancakes = await home.RecipeAsync("Pancakes", null, new IngredientRequest("flour", 250, "g"), new IngredientRequest("Milk", 1, "l"));
        var cake = await home.RecipeAsync("Cake", null, new IngredientRequest("Flour", 2, "cups"));
        var plan = (await home.PlanAsync(Week)).Id;
        await SucceedsAsync(home.AssignRecipeAsync(plan, "Monday", "Breakfast", bread));
        await SucceedsAsync(home.AssignRecipeAsync(plan, "Saturday", "Breakfast", pancakes));
        await SucceedsAsync(home.AssignRecipeAsync(plan, "Sunday", "AfternoonSnack", cake));

        var list = await ReadAsync<RequestShoppingListResponse>(home.RequestShoppingAsync(plan));

        var items = (await home.OpenListAsync(list.ShoppingListId)).Items;
        items.Should().HaveCount(4);
        items.Count(item => item.Name.Equals("flour", StringComparison.OrdinalIgnoreCase)).Should().Be(2);
        var saved = await home.OpenPlanAsync(plan);
        (saved.ShoppingListId, saved.ShoppingListVersion).Should().Be((list.ShoppingListId, 1));
    }

    [Fact]
    public async Task A_shopping_list_adds_the_quantities_of_every_time_a_recipe_is_planned()
    {
        var home = await CreateAsync(app);
        var bread = await home.RecipeAsync("Bread", null, new IngredientRequest("Flour", 500, "g"));
        var pancakes = await home.RecipeAsync("Pancakes", null, new IngredientRequest("flour", 250, "g"));
        var biscuits = await home.RecipeAsync("Biscuits", null, new IngredientRequest("Flour", null, "g"));
        var plan = (await home.PlanAsync(Week)).Id;
        await SucceedsAsync(home.AssignRecipeAsync(plan, "Monday", "Breakfast", bread));
        await SucceedsAsync(home.AssignRecipeAsync(plan, "Friday", "Breakfast", bread));
        await SucceedsAsync(home.AssignRecipeAsync(plan, "Saturday", "Breakfast", pancakes));
        await SucceedsAsync(home.AssignRecipeAsync(plan, "Sunday", "AfternoonSnack", biscuits));

        var list = await ReadAsync<RequestShoppingListResponse>(home.RequestShoppingAsync(plan));

        var item = (await home.OpenListAsync(list.ShoppingListId)).Items.Should().ContainSingle().Subject;
        item.Name.Should().BeEquivalentTo("flour");
        item.Quantity.Should().StartWith("1250").And.EndWith(" g");
    }

    [Fact]
    public async Task Each_request_creates_a_new_shopping_list_and_keeps_the_last_one_as_it_was()
    {
        var home = await CreateAsync(app);
        var plan = (await home.PlanAsync(Week)).Id;
        await SucceedsAsync(home.AssignRecipeAsync(plan, "Monday", "Dinner",
            await home.RecipeAsync("Omelette", null, new IngredientRequest("Eggs", 6, null))));
        var first = await ReadAsync<RequestShoppingListResponse>(home.RequestShoppingAsync(plan));
        var before = await home.OpenListAsync(first.ShoppingListId);
        await SucceedsAsync(home.AssignRecipeAsync(plan, "Friday", "Dinner",
            await home.RecipeAsync("Salad", null, new IngredientRequest("Tomatoes", 4, null))));

        var second = await ReadAsync<RequestShoppingListResponse>(home.RequestShoppingAsync(plan));

        second.ShoppingListId.Should().NotBe(first.ShoppingListId);
        (await home.OpenListAsync(second.ShoppingListId)).Items.Select(item => item.Name).Should().BeEquivalentTo("Eggs", "Tomatoes");
        (await home.OpenListAsync(first.ShoppingListId)).Items.Should().BeEquivalentTo(before.Items);
        var saved = await home.OpenPlanAsync(plan);
        (saved.ShoppingListId, saved.ShoppingListVersion).Should().Be((second.ShoppingListId, 2));
    }

    [Fact]
    public async Task A_plan_without_recipes_has_no_shopping_list()
    {
        var home = await CreateAsync(app);
        var plan = (await home.PlanAsync(Week)).Id;
        await SucceedsAsync(home.AssignAsync(plan, "Monday", "Dinner", new("FreeText", FreeText: "Pizza out")));

        await IsRefusedAsync(home.RequestShoppingAsync(plan));

        (await home.ListCountAsync()).Should().Be(0);
        (await home.OpenPlanAsync(plan)).ShoppingListVersion.Should().Be(0);
    }
}
