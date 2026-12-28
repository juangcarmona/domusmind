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

internal static class RemoveRecipeIngredient
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapDelete("/api/recipes/{recipeId:guid}/ingredients/{ingredientName}", (Guid recipeId, string ingredientName,
            ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
            MealPlanningEndpoint.Execute(currentUser, async userId =>
                Results.Ok(await commands.Dispatch(new RemoveRecipeIngredientCommand(recipeId, ingredientName, userId), ct))))
            .Produces<RemoveRecipeIngredientResponse>(StatusCodes.Status200OK)
            .RequireAuthorization().WithTags("Recipes");
    }

    internal sealed record RemoveRecipeIngredientCommand(
        Guid RecipeId,
        string IngredientName,
        Guid RequestedByUserId) : ICommand<RemoveRecipeIngredientResponse>;

    internal sealed class RemoveRecipeIngredientCommandHandler : ICommandHandler<RemoveRecipeIngredientCommand, RemoveRecipeIngredientResponse>
    {
        private readonly MealPlanningDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;

        public RemoveRecipeIngredientCommandHandler(
            MealPlanningDbContext dbContext,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
        }

        public async Task<RemoveRecipeIngredientResponse> Handle(RemoveRecipeIngredientCommand command, CancellationToken cancellationToken)
        {
            var recipeId = RecipeId.From(command.RecipeId);

            var recipe = await _dbContext.Set<Recipe>()
                .Include(r => r.Ingredients)
                .FirstOrDefaultAsync(r => r.Id == recipeId, cancellationToken);

            if (recipe is null)
                throw new InvalidOperationException($"Recipe '{command.RecipeId}' not found.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, recipe.FamilyId.Value, cancellationToken);

            if (!canAccess)
                throw new UnauthorizedAccessException("Access to this family is denied.");

            recipe.RemoveIngredient(command.IngredientName);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return new RemoveRecipeIngredientResponse(
                command.RecipeId,
                command.IngredientName,
                recipe.Ingredients.Count);
        }
    }
}
