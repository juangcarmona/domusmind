using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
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

internal static class UpdateRecipe
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPut("/api/recipes/{recipeId:guid}", (Guid recipeId, UpdateRecipeRequest request,
            ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
            MealPlanningEndpoint.Execute(currentUser, async userId =>
                Results.Ok(await commands.Dispatch(
                    new UpdateRecipeCommand(recipeId, request.Name, request.Description, request.PrepTimeMinutes,
                        request.CookTimeMinutes, request.Servings, request.IsFavorite, request.AllowedMealTypes,
                        request.Tags, userId), ct))))
            .Produces<UpdateRecipeResponse>(StatusCodes.Status200OK)
            .RequireAuthorization().WithTags("Recipes");
    }

    internal sealed record UpdateRecipeCommand(
        Guid RecipeId,
        string Name,
        string? Description,
        int? PrepTimeMinutes,
        int? CookTimeMinutes,
        int? Servings,
        bool IsFavorite,
        IReadOnlyList<string>? AllowedMealTypes,
        IReadOnlyList<string>? Tags,
        Guid RequestedByUserId) : ICommand<UpdateRecipeResponse>;

    internal sealed class UpdateRecipeCommandHandler : ICommandHandler<UpdateRecipeCommand, UpdateRecipeResponse>
    {
        private readonly MealPlanningDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;

        public UpdateRecipeCommandHandler(
            MealPlanningDbContext dbContext,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
        }

        public async Task<UpdateRecipeResponse> Handle(UpdateRecipeCommand command, CancellationToken cancellationToken)
        {
            var recipeId = RecipeId.From(command.RecipeId);

            var recipe = await _dbContext.Set<Recipe>()
                .FirstOrDefaultAsync(r => r.Id == recipeId, cancellationToken);

            if (recipe is null)
                throw new InvalidOperationException($"Recipe '{command.RecipeId}' not found.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, recipe.FamilyId.Value, cancellationToken);

            if (!canAccess)
                throw new UnauthorizedAccessException("Access to this family is denied.");

            // Enforce name uniqueness within the family (excluding this recipe)
            var nameConflict = await _dbContext.Set<Recipe>()
                .AnyAsync(r => r.FamilyId == recipe.FamilyId
                            && r.Name == command.Name
                            && r.Id != recipeId, cancellationToken);

            if (nameConflict)
                throw new InvalidOperationException($"A recipe named '{command.Name}' already exists in this family.");

            var allowedMealTypes = command.AllowedMealTypes?
                .Select(s => Enum.TryParse<MealType>(s, ignoreCase: true, out var mealType)
                    ? mealType : throw new InvalidOperationException($"Invalid MealType: '{s}'."))
                .ToList();

            recipe.Update(
                command.Name,
                command.Description,
                command.PrepTimeMinutes,
                command.CookTimeMinutes,
                command.Servings,
                command.IsFavorite,
                allowedMealTypes,
                command.Tags);

            await _dbContext.SaveChangesAsync(cancellationToken);

            return new UpdateRecipeResponse(
                recipe.Id.Value,
                recipe.FamilyId.Value,
                recipe.Name,
                recipe.TotalTimeMinutes,
                recipe.IsFavorite);
        }
    }
}
