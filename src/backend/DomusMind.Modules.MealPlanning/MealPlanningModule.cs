using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Modules.MealPlanning.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.MealPlanning;

public static class MealPlanningModule
{
    public static IServiceCollection AddMealPlanningHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateMealPlan.CreateMealPlanCommand, CreateMealPlanResponse>, CreateMealPlan.CreateMealPlanCommandHandler>();
        services.AddScoped<ICommandHandler<ActivateMealPlan.Command, MealPlanStatusResponse>, ActivateMealPlan.Handler>();
        services.AddScoped<ICommandHandler<FinishMealPlan.Command, MealPlanStatusResponse>, FinishMealPlan.Handler>();
        services.AddScoped<ICommandHandler<UpdateMealSlot.UpdateMealSlotCommand, UpdateMealSlotResponse>, UpdateMealSlot.UpdateMealSlotCommandHandler>();
        services.AddScoped<ICommandHandler<ApplyWeeklyTemplate.ApplyWeeklyTemplateCommand, ApplyWeeklyTemplateResponse>, ApplyWeeklyTemplate.ApplyWeeklyTemplateCommandHandler>();
        services.AddScoped<ICommandHandler<CopyMealPlanFromPreviousWeek.CopyMealPlanFromPreviousWeekCommand, CopyMealPlanFromPreviousWeekResponse>, CopyMealPlanFromPreviousWeek.CopyMealPlanFromPreviousWeekCommandHandler>();
        services.AddScoped<ICommandHandler<RequestShoppingList.RequestShoppingListCommand, RequestShoppingListResponse>, RequestShoppingList.RequestShoppingListCommandHandler>();
        services.AddScoped<ICommandHandler<CreateWeeklyTemplate.CreateWeeklyTemplateCommand, CreateWeeklyTemplateResponse>, CreateWeeklyTemplate.CreateWeeklyTemplateCommandHandler>();
        services.AddScoped<ICommandHandler<CreateRecipe.CreateRecipeCommand, CreateRecipeResponse>, CreateRecipe.CreateRecipeCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateRecipe.UpdateRecipeCommand, UpdateRecipeResponse>, UpdateRecipe.UpdateRecipeCommandHandler>();
        services.AddScoped<ICommandHandler<DeleteRecipe.DeleteRecipeCommand, DeleteRecipeResponse>, DeleteRecipe.DeleteRecipeCommandHandler>();
        services.AddScoped<ICommandHandler<AddRecipeIngredient.AddRecipeIngredientCommand, AddRecipeIngredientResponse>, AddRecipeIngredient.AddRecipeIngredientCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateRecipeIngredient.UpdateRecipeIngredientCommand, UpdateRecipeIngredientResponse>, UpdateRecipeIngredient.UpdateRecipeIngredientCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveRecipeIngredient.RemoveRecipeIngredientCommand, RemoveRecipeIngredientResponse>, RemoveRecipeIngredient.RemoveRecipeIngredientCommandHandler>();
        services.AddScoped<IQueryHandler<GetMealPlan.GetMealPlanQuery, GetMealPlanResponse>, GetMealPlan.GetMealPlanQueryHandler>();
        services.AddScoped<IQueryHandler<GetMealPlansForAgenda.GetMealPlansForAgendaQuery, MealPlansForAgendaResponse>, GetMealPlansForAgenda.GetMealPlansForAgendaQueryHandler>();
        services.AddScoped<IQueryHandler<GetFamilyRecipes.GetFamilyRecipesQuery, GetFamilyRecipesResponse>, GetFamilyRecipes.GetFamilyRecipesQueryHandler>();
        services.AddScoped<IQueryHandler<GetRecipeDetail.GetRecipeDetailQuery, GetRecipeDetailResponse?>, GetRecipeDetail.GetRecipeDetailQueryHandler>();
        services.AddScoped<IMealPlanQueries, MealPlanQueries>();
        services.AddScoped<IMealPlanWeekReader, MealPlanWeekReader>();
        services.AddScoped<IMealPlanAgendaReader, MealPlanAgendaReader>();
        services.AddScoped<IShoppingListSourceReader, ShoppingListSourceReader>();
        return services;
    }

    public static IEndpointRouteBuilder MapMealPlanningEndpoints(this IEndpointRouteBuilder routes)
    {
        CreateMealPlan.MapEndpoint(routes);
        GetMealPlan.MapEndpoint(routes);
        ActivateMealPlan.MapEndpoint(routes);
        FinishMealPlan.MapEndpoint(routes);
        UpdateMealSlot.MapEndpoint(routes);
        ApplyWeeklyTemplate.MapEndpoint(routes);
        CopyMealPlanFromPreviousWeek.MapEndpoint(routes);
        RequestShoppingList.MapEndpoint(routes);
        GetMealPlansForAgenda.MapEndpoint(routes);
        CreateWeeklyTemplate.MapEndpoint(routes);
        CreateRecipe.MapEndpoint(routes);
        GetFamilyRecipes.MapEndpoint(routes);
        GetRecipeDetail.MapEndpoint(routes);
        UpdateRecipe.MapEndpoint(routes);
        DeleteRecipe.MapEndpoint(routes);
        AddRecipeIngredient.MapEndpoint(routes);
        UpdateRecipeIngredient.MapEndpoint(routes);
        RemoveRecipeIngredient.MapEndpoint(routes);
        return routes;
    }

    public static IServiceCollection AddMealPlanningPersistence(this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.AddDbContext<MealPlanningDbContext>(options => MealPlanningPersistence.Configure(options, connectionString));
        services.AddScoped<IEventLogCommitParticipant, MealPlanningEventCommitParticipant>();
        return services;
    }

    public static async Task MigrateMealPlanningAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MealPlanningDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
