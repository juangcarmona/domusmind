using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Operation.Recipes;

/// <summary>Wires the maintenance recipes into the module (ADR-0033).</summary>
internal static class RecipeRoutes
{
    public static void AddRecipes(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<RefreshRecipes.Command, Done>, RefreshRecipes.Handler>();
        services.AddScoped<ICommandHandler<PlanRecipe.Command, RecipeRunAccepted>, PlanRecipe.Handler>();
        services.AddScoped<ICommandHandler<ApproveRecipe.Command, ApproveRecipe.RecipeApproved>, ApproveRecipe.Handler>();
        services.AddScoped<ICommandHandler<RunRecipe.Command, RecipeRunAccepted>, RunRecipe.Handler>();
        services.AddScoped<ICommandHandler<ChangeRecipeApproval.Command, Done>, ChangeRecipeApproval.Handler>();
        services.AddScoped<IQueryHandler<ListRecipes.Query, IReadOnlyList<ListRecipes.RecipeNodeModel>>, ListRecipes.Handler>();
        services.AddScoped<IQueryHandler<ReadRecipeRun.Query, ReadRecipeRun.RecipeRunDetailModel>, ReadRecipeRun.Handler>();
        services.AddScoped<IScheduledMaintenance, ScheduledMaintenance>();
        services.AddScoped<RecipeEngine>();
    }

    public static void MapRecipes(this RouteGroupBuilder operatorGroup)
    {
        ListRecipes.MapEndpoint(operatorGroup);
        RefreshRecipes.MapEndpoint(operatorGroup);
        PlanRecipe.MapEndpoint(operatorGroup);
        ApproveRecipe.MapEndpoint(operatorGroup);
        RunRecipe.MapEndpoint(operatorGroup);
        ChangeRecipeApproval.MapEndpoints(operatorGroup);
        ReadRecipeRun.MapEndpoint(operatorGroup);
    }
}
