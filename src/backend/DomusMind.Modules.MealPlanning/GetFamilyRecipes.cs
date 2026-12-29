using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Modules.MealPlanning.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.MealPlanning;

internal static class GetFamilyRecipes
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/recipes/family/{familyId:guid}", (Guid familyId, string? mealType,
            ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
            MealPlanningEndpoint.Execute(currentUser, async userId =>
            {
                MealType? parsedMealType = null;
                if (!string.IsNullOrWhiteSpace(mealType) && Enum.TryParse<MealType>(mealType, ignoreCase: true, out var mt))
                    parsedMealType = mt;
                return Results.Ok(await queries.Dispatch(new GetFamilyRecipesQuery(familyId, userId, parsedMealType), ct));
            }, invalidOperationIsBadRequest: false)).Produces<GetFamilyRecipesResponse>(StatusCodes.Status200OK)
            .RequireAuthorization().WithTags("Recipes");
    }

    internal sealed record GetFamilyRecipesQuery(
        Guid FamilyId,
        Guid RequestedByUserId,
        MealType? MealType = null) : IQuery<GetFamilyRecipesResponse>;

    internal sealed class GetFamilyRecipesQueryHandler : IQueryHandler<GetFamilyRecipesQuery, GetFamilyRecipesResponse>
    {
        private readonly MealPlanningDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;

        public GetFamilyRecipesQueryHandler(
            MealPlanningDbContext dbContext,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
        }

        public async Task<GetFamilyRecipesResponse> Handle(GetFamilyRecipesQuery query, CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, query.FamilyId, cancellationToken);

            if (!canAccess)
                throw new UnauthorizedAccessException("Access to this family is denied.");

            var familyId = FamilyId.From(query.FamilyId);

            var recipesQuery = _dbContext.Set<Recipe>()
                .AsNoTracking()
                .Where(r => r.FamilyId == familyId);

            var recipes = await recipesQuery
                .Include(r => r.Ingredients)
                .OrderBy(r => r.Name)
                .ToListAsync(cancellationToken);

            // The allowed meal types are one text column, so the database cannot filter by them. No types means no restriction.
            var offered = query.MealType is { } mealType
                ? recipes.Where(r => r.AllowedMealTypes.Count == 0 || r.AllowedMealTypes.Contains(mealType))
                : recipes;

            var items = offered.Select(r => new FamilyRecipeItem(
                    r.Id.Value,
                    r.FamilyId.Value,
                    r.Name,
                    r.Description,
                    r.PrepTimeMinutes,
                    r.CookTimeMinutes,
                    r.PrepTimeMinutes.HasValue && r.CookTimeMinutes.HasValue
                        ? r.PrepTimeMinutes.Value + r.CookTimeMinutes.Value
                        : (int?)null,
                    r.Servings,
                    r.IsFavorite,
                    r.Tags,
                    r.AllowedMealTypes.Select(m => m.ToString()).ToList(),
                    r.Ingredients.Count,
                    r.CreatedAtUtc))
                .ToList();

            return new GetFamilyRecipesResponse(items);
        }
    }
}
