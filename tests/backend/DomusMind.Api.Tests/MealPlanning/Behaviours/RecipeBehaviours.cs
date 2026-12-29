using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Modules.MealPlanning.Contracts;
using FluentAssertions;
using static DomusMind.Api.Tests.MealPlanning.Behaviours.MealsHousehold;

namespace DomusMind.Api.Tests.MealPlanning.Behaviours;

/// <summary>The recipe library of a household through the API of the composed application, on PostgreSQL.</summary>
[Collection(ComposedAppCollection.Name)]
public sealed class RecipeBehaviours(ComposedApp app)
{
    [Fact]
    public async Task A_new_recipe_is_in_the_library_of_its_household_and_shows_every_detail()
    {
        var home = await CreateAsync(app);
        var recipe = Guid.NewGuid();

        await SucceedsAsync(home.Client.PostAsJsonAsync("/api/recipes", new CreateRecipeRequest(recipe, home.Home.Id, "Pasta Bolognese",
            "A family classic", 15, 30, 4, true, ["Lunch", "Dinner"], ["pasta", "batch"],
            [new("Olive oil", 2, "tbsp"), new("Salt", null, null)])));

        var detail = await home.OpenRecipeAsync(recipe);
        (detail.Name, detail.Description, detail.PrepTimeMinutes, detail.CookTimeMinutes, detail.TotalTimeMinutes, detail.Servings, detail.IsFavorite)
            .Should().Be(("Pasta Bolognese", "A family classic", 15, 30, 45, 4, true));
        detail.Tags.Should().Equal("pasta", "batch");
        detail.AllowedMealTypes.Should().Equal("Lunch", "Dinner");
        detail.Ingredients.Should().BeEquivalentTo([new IngredientDetail("Olive oil", 2, "tbsp"), new IngredientDetail("Salt", null, null)]);
        (await home.RecipesAsync()).Should().ContainSingle(item => item.Id == recipe);
        (await (await CreateAsync(app)).RecipesAsync()).Should().BeEmpty();
        await SucceedsAsync(home.AssignRecipeAsync((await home.PlanAsync(Week)).Id, "Monday", "Dinner", recipe));
    }

    [Fact]
    public async Task The_library_lists_every_recipe_by_name_with_its_summary()
    {
        var home = await CreateAsync(app);
        await home.RecipeAsync("Tortilla", null, new IngredientRequest("Eggs", 6, null), new IngredientRequest("Potatoes", 1, "kg"));
        await home.RecipeAsync("Apple pie");
        await home.RecipeAsync("Gazpacho");

        var recipes = await home.RecipesAsync();

        recipes.Select(item => item.Name).Should().Equal("Apple pie", "Gazpacho", "Tortilla");
        var last = recipes[2];
        (last.CookTimeMinutes, last.Servings, last.Tags.Count, last.IngredientCount).Should().Be((30, 4, 1, 2));
    }

    [Fact]
    public async Task Two_recipes_of_a_household_do_not_share_a_name()
    {
        var home = await CreateAsync(app);
        var bolognese = await home.RecipeAsync("Pasta Bolognese");
        var pesto = await home.RecipeAsync("Pasta Pesto");
        var before = (await home.OpenRecipeAsync(bolognese), await home.OpenRecipeAsync(pesto));

        await IsRefusedAsync(home.SendRecipeAsync("Pasta Bolognese"));
        await IsRefusedAsync(home.UpdateRecipeAsync(pesto, new("Pasta Bolognese", "Changed", null, null, null, true, null, null)));

        (await home.RecipesAsync()).Should().HaveCount(2);
        (await home.OpenRecipeAsync(bolognese), await home.OpenRecipeAsync(pesto)).Should().BeEquivalentTo(before);
        await (await CreateAsync(app)).RecipeAsync("Pasta Bolognese");
    }

    [Fact]
    public async Task An_update_replaces_every_detail_of_the_recipe()
    {
        var home = await CreateAsync(app);
        var recipe = await home.RecipeAsync("Soup", ["Lunch"], new IngredientRequest("Carrots", 3, null));
        var before = await home.OpenRecipeAsync(recipe);

        await SucceedsAsync(home.UpdateRecipeAsync(recipe, new("Carrot soup", "With ginger", 10, null, 6, true, ["Dinner"], ["winter"])));

        var after = await home.OpenRecipeAsync(recipe);
        (after.Name, after.Description, after.PrepTimeMinutes, after.CookTimeMinutes, after.TotalTimeMinutes, after.Servings, after.IsFavorite)
            .Should().Be(("Carrot soup", "With ginger", 10, null, null, 6, true));
        after.AllowedMealTypes.Should().Equal("Dinner");
        after.Tags.Should().Equal("winter");
        after.Ingredients.Should().ContainSingle();
        after.UpdatedAtUtc.Should().BeAfter(before.UpdatedAtUtc);
    }

    [Fact]
    public async Task The_ingredients_of_a_recipe_can_change_one_at_a_time()
    {
        var home = await CreateAsync(app);
        var recipe = await home.RecipeAsync("Bread", null, new IngredientRequest("Olive oil", 2, "tbsp"));
        var route = $"/api/recipes/{recipe}/ingredients";

        await SucceedsAsync(home.Client.PostAsJsonAsync(route, new AddRecipeIngredientRequest("Flour", 500, "g")));
        await IsRefusedAsync(home.Client.PostAsJsonAsync(route, new AddRecipeIngredientRequest("olive oil", 9, "l")));
        (await home.OpenRecipeAsync(recipe)).Ingredients.Should().BeEquivalentTo(
            [new IngredientDetail("Olive oil", 2, "tbsp"), new IngredientDetail("Flour", 500, "g")]);

        await SucceedsAsync(home.Client.PutAsJsonAsync($"{route}/flour", new UpdateRecipeIngredientRequest(1, "kg")));
        (await home.OpenRecipeAsync(recipe)).Ingredients.Should().ContainEquivalentOf(new IngredientDetail("Flour", 1, "kg"));

        await SucceedsAsync(home.Client.DeleteAsync($"{route}/Olive%20oil"));
        (await home.OpenRecipeAsync(recipe)).Ingredients.Should().Equal(new IngredientDetail("Flour", 1, "kg"));
    }

    [Theory]
    [InlineData]
    [InlineData("Draft")]
    [InlineData("Completed")]
    [InlineData("Draft", "Completed")]
    public async Task A_recipe_that_no_Active_plan_uses_can_be_deleted(params string[] plans)
    {
        var home = await CreateAsync(app);
        var recipe = await home.RecipeAsync("Fish pie");
        var used = new List<Guid>();
        foreach (var status in plans)
        {
            var plan = (await home.PlanAsync(Week.AddDays(7 * used.Count))).Id;
            await SucceedsAsync(home.AssignRecipeAsync(plan, "Friday", "Dinner", recipe));
            if (status == "Completed")
            {
                await SucceedsAsync(home.ActivateAsync(plan));
                await SucceedsAsync(home.FinishAsync(plan));
            }

            used.Add(plan);
        }

        await SucceedsAsync(home.DeleteRecipeAsync(recipe));

        (await home.RecipesAsync()).Should().BeEmpty();
        await IsRefusedAsync(home.Client.GetAsync($"/api/recipes/{recipe}"), HttpStatusCode.NotFound);
        foreach (var plan in used)
        {
            var slot = await home.SlotAsync(plan, "Friday", "Dinner");
            (slot.MealSourceType, slot.Recipe).Should().Be(("Recipe", null));
        }

        await IsRefusedAsync(home.AssignRecipeAsync((await home.PlanAsync(Week.AddDays(70))).Id, "Monday", "Dinner", recipe));
    }

    [Fact]
    public async Task A_recipe_of_an_Active_plan_is_not_deleted()
    {
        var home = await CreateAsync(app);
        var recipe = await home.RecipeAsync("Fish pie");
        var plan = await home.ActivePlanAsync(Week);
        await SucceedsAsync(home.AssignRecipeAsync(plan, "Friday", "Dinner", recipe));

        await IsRefusedAsync(home.DeleteRecipeAsync(recipe));

        (await home.RecipesAsync()).Should().ContainSingle();
        (await home.SlotAsync(plan, "Friday", "Dinner")).Recipe!.Name.Should().Be("Fish pie");
    }

    [Fact]
    public async Task Only_recipes_for_the_meal_are_offered()
    {
        var home = await CreateAsync(app);
        await home.RecipeAsync("Stew", ["Dinner"]);
        await home.RecipeAsync("Fruit salad");

        foreach (var meal in new[] { "Breakfast", "MidMorningSnack", "Lunch", "AfternoonSnack" })
            (await home.RecipesAsync(meal)).Select(item => item.Name).Should().Equal("Fruit salad");
        (await home.RecipesAsync("Dinner")).Select(item => item.Name).Should().Equal("Fruit salad", "Stew");
        await IsRefusedAsync(home.SendRecipeAsync("Brunch", ["Brunch"]));
    }

    [Fact]
    public async Task A_recipe_outside_the_library_is_not_found()
    {
        var home = await CreateAsync(app);
        var foreign = await (await CreateAsync(app)).RecipeAsync("Secret sauce");

        await IsRefusedAsync(home.Client.GetAsync($"/api/recipes/{Guid.NewGuid()}"), HttpStatusCode.NotFound);
        await IsRefusedAsync(home.Client.GetAsync($"/api/recipes/{foreign}"), HttpStatusCode.NotFound);
    }
}
