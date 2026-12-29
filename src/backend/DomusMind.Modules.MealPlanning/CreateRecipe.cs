using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Domain.MealPlanning.ValueObjects;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Modules.MealPlanning.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.MealPlanning;

internal static class CreateRecipe
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/recipes", (CreateRecipeRequest request,
            ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
            MealPlanningEndpoint.Execute(currentUser, async userId =>
            {
                var response = await commands.Dispatch(
                    new CreateRecipeCommand(request.RecipeId, request.FamilyId, request.Name,
                        request.Description, request.PrepTimeMinutes, request.CookTimeMinutes,
                        request.Servings, request.IsFavorite, request.AllowedMealTypes, request.Tags,
                        request.Ingredients, userId), ct);
                return Results.Created($"/api/recipes/{response.Id}", response);
            })).Produces<CreateRecipeResponse>(StatusCodes.Status201Created)
            .RequireAuthorization().WithTags("Recipes");
    }

    internal sealed record CreateRecipeCommand(
        Guid RecipeId,
        Guid FamilyId,
        string Name,
        string? Description,
        int? PrepTimeMinutes,
        int? CookTimeMinutes,
        int? Servings,
        bool IsFavorite,
        IReadOnlyList<string>? AllowedMealTypes,
        IReadOnlyList<string>? Tags,
        IReadOnlyList<IngredientRequest>? Ingredients,
        Guid RequestedByUserId) : ICommand<CreateRecipeResponse>;

    internal sealed class CreateRecipeCommandHandler : ICommandHandler<CreateRecipeCommand, CreateRecipeResponse>
    {
        private readonly MealPlanningDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;

        public CreateRecipeCommandHandler(
            MealPlanningDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
        }

        public async Task<CreateRecipeResponse> Handle(
            CreateRecipeCommand command,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);
            if (!canAccess)
                throw new UnauthorizedAccessException("Access to this family is denied.");

            var familyId = FamilyId.From(command.FamilyId);

            var nameExists = await _dbContext.Set<Recipe>()
                .AnyAsync(r => r.FamilyId == familyId && r.Name == command.Name, cancellationToken);
            if (nameExists)
                throw new InvalidOperationException($"A recipe named '{command.Name}' already exists in this family.");

            var allowedMealTypes = command.AllowedMealTypes?
                .Select(s => Enum.TryParse<MealType>(s, ignoreCase: true, out var mealType)
                    ? mealType : throw new InvalidOperationException($"Invalid MealType: '{s}'."))
                .ToList();

            var now = DateTime.UtcNow;
            var recipeId = RecipeId.From(command.RecipeId);

            var recipe = Recipe.Create(
                recipeId,
                familyId,
                command.Name,
                command.Description,
                command.PrepTimeMinutes,
                command.CookTimeMinutes,
                command.Servings,
                command.IsFavorite,
                allowedMealTypes,
                command.Tags,
                now);

            if (command.Ingredients is { Count: > 0 })
            {
                var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var ing in command.Ingredients)
                {
                    if (!seenNames.Add(ing.Name))
                        throw new InvalidOperationException($"Duplicate ingredient name '{ing.Name}' in request.");

                    recipe.AddIngredient(Ingredient.Create(
                        IngredientId.New(),
                        ing.Name,
                        recipeId,
                        ing.Quantity,
                        ing.Unit,
                        now));
                }
            }

            _dbContext.Set<Recipe>().Add(recipe);

            await _eventLogWriter.WriteAsync([recipe], cancellationToken);
            recipe.ClearDomainEvents();

            return new CreateRecipeResponse(
                recipe.Id.Value,
                recipe.FamilyId.Value,
                recipe.Name,
                recipe.Ingredients.Count,
                recipe.TotalTimeMinutes,
                recipe.IsFavorite);
        }
    }
}
