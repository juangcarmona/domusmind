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

internal static class UpdateRecipeIngredient
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPut("/api/recipes/{recipeId:guid}/ingredients/{ingredientName}", (Guid recipeId, string ingredientName,
            UpdateRecipeIngredientRequest request,
            ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
            MealPlanningEndpoint.Execute(currentUser, async userId =>
                Results.Ok(await commands.Dispatch(
                    new UpdateRecipeIngredientCommand(recipeId, ingredientName, request.Quantity, request.Unit, userId), ct))))
            .Produces<UpdateRecipeIngredientResponse>(StatusCodes.Status200OK)
            .RequireAuthorization().WithTags("Recipes");
    }

    internal sealed record UpdateRecipeIngredientCommand(
        Guid RecipeId,
        string IngredientName,
        decimal? Quantity,
        string? Unit,
        Guid RequestedByUserId) : ICommand<UpdateRecipeIngredientResponse>;

    internal sealed class UpdateRecipeIngredientCommandHandler : ICommandHandler<UpdateRecipeIngredientCommand, UpdateRecipeIngredientResponse>
    {
        private readonly MealPlanningDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;

        public UpdateRecipeIngredientCommandHandler(
            MealPlanningDbContext dbContext,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
        }

        public async Task<UpdateRecipeIngredientResponse> Handle(UpdateRecipeIngredientCommand command, CancellationToken cancellationToken)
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

            recipe.UpdateIngredient(command.IngredientName, command.Quantity, command.Unit);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return new UpdateRecipeIngredientResponse(
                command.RecipeId,
                command.IngredientName,
                command.Quantity,
                command.Unit);
        }
    }
}
