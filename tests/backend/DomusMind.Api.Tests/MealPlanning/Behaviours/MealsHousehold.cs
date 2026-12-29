using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.MealPlanning.Contracts;
using FluentAssertions;

namespace DomusMind.Api.Tests.MealPlanning.Behaviours;

/// <summary>
/// A household that plans its meals only through the API of the composed application, on PostgreSQL. Its week starts on Monday
/// unless a test changes it.
/// </summary>
internal sealed class MealsHousehold(Household home)
{
    public static readonly DateOnly Week = new(2027, 3, 8);

    public Household Home { get; } = home;
    public HttpClient Client => Home.Manager.Client;

    public static async Task<MealsHousehold> CreateAsync(ComposedApp app) => new(await Household.CreateAsync(app));

    public Task StartWeekOnAsync(string day) => SucceedsAsync(Client.PutAsJsonAsync($"/api/families/{Home.Id}/settings",
        new UpdateFamilySettingsRequest("Synthetic household", "en", day, null)));

    public async Task<CreateMealPlanResponse> PlanAsync(DateOnly week) =>
        await ReadAsync<CreateMealPlanResponse>(SendPlanAsync(week));

    public Task<HttpResponseMessage> SendPlanAsync(DateOnly week) =>
        Client.PostAsJsonAsync("/api/meal-plans", new CreateMealPlanRequest(Guid.NewGuid(), Home.Id, week));

    public async Task<Guid> ActivePlanAsync(DateOnly week)
    {
        var plan = (await PlanAsync(week)).Id;
        await SucceedsAsync(ActivateAsync(plan));
        return plan;
    }

    public Task<HttpResponseMessage> ActivateAsync(Guid plan) => Client.PostAsync($"/api/meal-plans/{plan}/activate", null);

    public Task<HttpResponseMessage> FinishAsync(Guid plan) => Client.PostAsync($"/api/meal-plans/{plan}/finish", null);

    public Task<HttpResponseMessage> CopyAsync(DateOnly week, Guid? source = null) => Client.PostAsJsonAsync(
        "/api/meal-plans/copy-from-previous-week", new CopyMealPlanFromPreviousWeekRequest(Guid.NewGuid(), Home.Id, week, source));

    public Task<HttpResponseMessage> AssignAsync(Guid plan, string day, string meal, UpdateMealSlotRequest content) =>
        Client.PutAsJsonAsync($"/api/meal-plans/{plan}/slots/{day}/{meal}", content);

    public Task<HttpResponseMessage> AssignRecipeAsync(Guid plan, string day, string meal, Guid recipe) =>
        AssignAsync(plan, day, meal, new("Recipe", recipe));

    public async Task<MealPlanDetail?> FindWeekAsync(DateOnly week) =>
        (await Client.GetFromJsonAsync<GetMealPlanResponse>($"/api/meal-plans/family/{Home.Id}/week/{week:yyyy-MM-dd}"))!.MealPlan;

    public async Task<MealPlanDetail> OpenPlanAsync(Guid plan) =>
        (await Client.GetFromJsonAsync<GetMealPlanResponse>($"/api/meal-plans/{plan}"))!.MealPlan!;

    public async Task<MealSlotDetail> SlotAsync(Guid plan, string day, string meal) =>
        (await OpenPlanAsync(plan)).Slots.Single(slot => slot.DayOfWeek == day && slot.MealType == meal);

    public async Task<IReadOnlyList<MealPlanAgendaSlot>> AgendaAsync(DateOnly from) =>
        (await Client.GetFromJsonAsync<MealPlansForAgendaResponse>($"/api/meal-plans/family/{Home.Id}/agenda/{from:yyyy-MM-dd}"))!.Slots;

    public Task<HttpResponseMessage> SendTemplateAsync(string name, params TemplateSlotRequest[] slots) =>
        Client.PostAsJsonAsync("/api/weekly-templates", new CreateWeeklyTemplateRequest(Guid.NewGuid(), Home.Id, name, slots));

    public async Task<Guid> TemplateAsync(string name, params TemplateSlotRequest[] slots) =>
        (await ReadAsync<CreateWeeklyTemplateResponse>(SendTemplateAsync(name, slots))).TemplateId;

    public Task<HttpResponseMessage> ApplyAsync(Guid template, DateOnly week) => Client.PostAsJsonAsync(
        "/api/meal-plans/apply-template", new ApplyWeeklyTemplateRequest(Guid.NewGuid(), Home.Id, week, template));

    public Task<HttpResponseMessage> RequestShoppingAsync(Guid plan) =>
        Client.PostAsJsonAsync($"/api/meal-plans/{plan}/shopping-list", new RequestShoppingListRequest(Home.Id));

    public async Task<GetListDetailResponse> OpenListAsync(Guid list) =>
        (await Client.GetFromJsonAsync<GetListDetailResponse>($"/api/shared-lists/{list}"))!;

    public async Task<int> ListCountAsync() =>
        (await Client.GetFromJsonAsync<GetFamilyListsResponse>($"/api/shared-lists/family/{Home.Id}"))!.Lists.Count;

    public async Task<int> TaskCountAsync() =>
        (await Client.GetFromJsonAsync<EnrichedTimelineResponse>($"/api/families/{Home.Id}/timeline/enriched?types=Task"))!
            .Groups.Sum(group => group.Entries.Count);

    public Task<HttpResponseMessage> SendRecipeAsync(string name, string[]? mealTypes = null, params IngredientRequest[] ingredients) =>
        Client.PostAsJsonAsync("/api/recipes", new CreateRecipeRequest(Guid.NewGuid(), Home.Id, name, null, 15, 30, 4,
            AllowedMealTypes: mealTypes, Tags: ["quick"], Ingredients: ingredients));

    public async Task<Guid> RecipeAsync(string name, string[]? mealTypes = null, params IngredientRequest[] ingredients) =>
        (await ReadAsync<CreateRecipeResponse>(SendRecipeAsync(name, mealTypes, ingredients))).Id;

    public Task<HttpResponseMessage> UpdateRecipeAsync(Guid recipe, UpdateRecipeRequest content) =>
        Client.PutAsJsonAsync($"/api/recipes/{recipe}", content);

    public Task<HttpResponseMessage> DeleteRecipeAsync(Guid recipe) => Client.DeleteAsync($"/api/recipes/{recipe}");

    public async Task<GetRecipeDetailResponse> OpenRecipeAsync(Guid recipe) =>
        (await Client.GetFromJsonAsync<GetRecipeDetailResponse>($"/api/recipes/{recipe}"))!;

    public async Task<IReadOnlyList<FamilyRecipeItem>> RecipesAsync(string? mealType = null) =>
        (await Client.GetFromJsonAsync<GetFamilyRecipesResponse>(
            $"/api/recipes/family/{Home.Id}{(mealType is null ? "" : $"?mealType={mealType}")}"))!.Recipes;

    public static async Task<T> ReadAsync<T>(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        response.IsSuccessStatusCode.Should().BeTrue($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public static async Task SucceedsAsync(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        response.IsSuccessStatusCode.Should().BeTrue($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    public static async Task IsRefusedAsync(Task<HttpResponseMessage> request, HttpStatusCode reason = HttpStatusCode.BadRequest)
    {
        using var response = await request;
        response.StatusCode.Should().Be(reason, await response.Content.ReadAsStringAsync());
    }
}
