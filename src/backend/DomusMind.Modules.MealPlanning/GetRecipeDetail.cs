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

internal static class GetRecipeDetail
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/recipes/{recipeId:guid}", (Guid recipeId,
            ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
            MealPlanningEndpoint.Execute(currentUser, async userId =>
            {
                var response = await queries.Dispatch(new GetRecipeDetailQuery(recipeId, userId), ct);
                return response is null ? Results.NotFound() : Results.Ok(response);
            }, invalidOperationIsBadRequest: false)).Produces<GetRecipeDetailResponse>(StatusCodes.Status200OK)
            .RequireAuthorization().WithTags("Recipes");
    }

    internal sealed record GetRecipeDetailQuery(
        Guid RecipeId,
        Guid RequestedByUserId) : IQuery<GetRecipeDetailResponse?>;

    internal sealed class GetRecipeDetailQueryHandler : IQueryHandler<GetRecipeDetailQuery, GetRecipeDetailResponse?>
    {
        private readonly MealPlanningDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;

        public GetRecipeDetailQueryHandler(
            MealPlanningDbContext dbContext,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
        }

        public async Task<GetRecipeDetailResponse?> Handle(GetRecipeDetailQuery query, CancellationToken cancellationToken)
        {
            var recipeId = RecipeId.From(query.RecipeId);

            var recipe = await _dbContext.Set<Recipe>()
                .AsNoTracking()
                .Include(r => r.Ingredients)
                .FirstOrDefaultAsync(r => r.Id == recipeId, cancellationToken);

            if (recipe is null)
                return null;

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, recipe.FamilyId.Value, cancellationToken);

            // The recipe of another household is as unknown as one that does not exist.
            if (!canAccess)
                return null;

            return new GetRecipeDetailResponse(
                recipe.Id.Value,
                recipe.FamilyId.Value,
                recipe.Name,
                recipe.Description,
                recipe.PrepTimeMinutes,
                recipe.CookTimeMinutes,
                recipe.TotalTimeMinutes,
                recipe.Servings,
                recipe.IsFavorite,
                recipe.Tags,
                recipe.AllowedMealTypes.Select(m => m.ToString()).ToList(),
                recipe.Ingredients.Select(i => new IngredientDetail(i.Name, i.Quantity, i.Unit)).ToList(),
                recipe.CreatedAtUtc,
                recipe.UpdatedAtUtc);
        }
    }
}
