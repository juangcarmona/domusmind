using System.Net;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.MealPlanning;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.MealPlanning;

/// <summary>The moved Meal Planning endpoints keep the paths, verbs, authorization and models of the controllers.</summary>
public sealed class MealPlanningOpenApiContractTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task Paths_verbs_and_models_of_the_former_controllers_are_unchanged()
    {
        await using var host = await AgentApiHost.StartAsync(database,
            configureApp: app => { app.MapMealPlanningEndpoints(); return Task.CompletedTask; });
        var swagger = host.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");

        var operations = swagger.Paths
            .Where(pair => pair.Key.StartsWith("/api/meal-plans", StringComparison.Ordinal)
                || pair.Key.StartsWith("/api/recipes", StringComparison.Ordinal)
                || pair.Key.StartsWith("/api/weekly-templates", StringComparison.Ordinal))
            .SelectMany(pair => pair.Value.Operations.Keys.Select(verb => (pair.Key, verb)))
            .ToArray();
        operations.Should().BeEquivalentTo(new[]
        {
            ("/api/meal-plans", OperationType.Post),
            ("/api/meal-plans/{planId}", OperationType.Get),
            ("/api/meal-plans/family/{familyId}/week/{weekStart}", OperationType.Get),
            ("/api/meal-plans/{planId}/slots/{dayOfWeek}/{mealType}", OperationType.Put),
            ("/api/meal-plans/apply-template", OperationType.Post),
            ("/api/meal-plans/copy-from-previous-week", OperationType.Post),
            ("/api/meal-plans/{planId}/shopping-list", OperationType.Post),
            ("/api/meal-plans/{planId}/activate", OperationType.Post),
            ("/api/meal-plans/{planId}/finish", OperationType.Post),
            ("/api/meal-plans/family/{familyId}/agenda/{weekStart}", OperationType.Get),
            ("/api/weekly-templates", OperationType.Post),
            ("/api/recipes", OperationType.Post),
            ("/api/recipes/family/{familyId}", OperationType.Get),
            ("/api/recipes/{recipeId}", OperationType.Get),
            ("/api/recipes/{recipeId}", OperationType.Put),
            ("/api/recipes/{recipeId}", OperationType.Delete),
            ("/api/recipes/{recipeId}/ingredients", OperationType.Post),
            ("/api/recipes/{recipeId}/ingredients/{ingredientName}", OperationType.Put),
            ("/api/recipes/{recipeId}/ingredients/{ingredientName}", OperationType.Delete)
        });

        swagger.Components.Schemas.Keys.Should().Contain([
            "CreateMealPlanRequest", "CreateMealPlanResponse", "UpdateMealSlotRequest", "ApplyWeeklyTemplateRequest",
            "CopyMealPlanFromPreviousWeekRequest", "RequestShoppingListRequest", "RequestShoppingListResponse",
            "MealPlansForAgendaResponse", "CreateWeeklyTemplateRequest", "CreateRecipeRequest", "UpdateRecipeRequest",
            "GetFamilyRecipesResponse", "GetRecipeDetailResponse", "AddRecipeIngredientRequest",
            "UpdateRecipeIngredientRequest", "GetMealPlanResponse"]);
        swagger.Components.Schemas["CreateMealPlanRequest"].Properties.Keys.Should()
            .Contain(["mealPlanId", "familyId", "weekStart", "responsibilityDomainId"]);
    }

    [Theory]
    [InlineData("/api/meal-plans/00000000-0000-0000-0000-000000000001")]
    [InlineData("/api/recipes/family/00000000-0000-0000-0000-000000000001")]
    [InlineData("/api/meal-plans/family/00000000-0000-0000-0000-000000000001/agenda/2026-10-12")]
    public async Task Every_route_requires_a_signed_in_user(string path)
    {
        await using var host = await AgentApiHost.StartAsync(database,
            configureApp: app => { app.MapMealPlanningEndpoints(); return Task.CompletedTask; });

        (await host.Client.GetAsync(path)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
