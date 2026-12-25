using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Modules.MealPlanning.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.MealPlanning;

internal static class GetMealPlansForAgenda
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/meal-plans/family/{familyId:guid}/agenda/{weekStart}", (Guid familyId, DateOnly weekStart,
            ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
            MealPlanningEndpoint.Execute(currentUser, async userId =>
                Results.Ok(await queries.Dispatch(new GetMealPlansForAgendaQuery(familyId, weekStart, userId), ct)),
                invalidOperationIsBadRequest: false)).Produces<MealPlansForAgendaResponse>(StatusCodes.Status200OK)
            .RequireAuthorization().WithTags("MealPlans");
    }

    internal sealed record GetMealPlansForAgendaQuery(
        Guid FamilyId,
        DateOnly WeekStart,
        Guid RequestedByUserId) : IQuery<MealPlansForAgendaResponse>;

    internal sealed class GetMealPlansForAgendaQueryHandler
        : IQueryHandler<GetMealPlansForAgendaQuery, MealPlansForAgendaResponse>
    {
        private readonly MealPlanningDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;

        public GetMealPlansForAgendaQueryHandler(
            MealPlanningDbContext dbContext,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
        }

        public async Task<MealPlansForAgendaResponse> Handle(
            GetMealPlansForAgendaQuery query,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, query.FamilyId, cancellationToken);
            if (!canAccess)
                throw new UnauthorizedAccessException("Access to this family is denied.");

            var familyId = FamilyId.From(query.FamilyId);
            return await MealPlansForAgendaProjection.ReadAsync(_dbContext, familyId, query.WeekStart, cancellationToken);
        }
    }
}
