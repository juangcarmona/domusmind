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

internal static class AddRecipeIngredient
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/recipes/{recipeId:guid}/ingredients", (Guid recipeId, AddRecipeIngredientRequest request,
            ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
            MealPlanningEndpoint.Execute(currentUser, async userId =>
            {
                var response = await commands.Dispatch(
                    new AddRecipeIngredientCommand(recipeId, request.Name, request.Quantity, request.Unit, userId), ct);
                return Results.Created($"/api/recipes/{recipeId}", response);
            })).Produces<AddRecipeIngredientResponse>(StatusCodes.Status201Created)
            .RequireAuthorization().WithTags("Recipes");
    }

    internal sealed record AddRecipeIngredientCommand(
        Guid RecipeId,
        string Name,
        decimal? Quantity,
        string? Unit,
        Guid RequestedByUserId) : ICommand<AddRecipeIngredientResponse>;

    internal sealed class AddRecipeIngredientCommandHandler : ICommandHandler<AddRecipeIngredientCommand, AddRecipeIngredientResponse>
    {
        private readonly MealPlanningDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;

        public AddRecipeIngredientCommandHandler(
            MealPlanningDbContext dbContext,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
        }

        public async Task<AddRecipeIngredientResponse> Handle(AddRecipeIngredientCommand command, CancellationToken cancellationToken)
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

            recipe.AddIngredient(Ingredient.Create(
                IngredientId.New(),
                command.Name,
                recipeId,
                command.Quantity,
                command.Unit,
                DateTime.UtcNow));

            await _dbContext.SaveChangesAsync(cancellationToken);

            return new AddRecipeIngredientResponse(
                command.RecipeId,
                command.Name,
                recipe.Ingredients.Count);
        }
    }
}
