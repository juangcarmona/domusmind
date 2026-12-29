using DomusMind.Modules.Family.Contracts;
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

internal static class CreateMealPlan
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/meal-plans", (CreateMealPlanRequest request,
            ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
            MealPlanningEndpoint.Execute(currentUser, async userId =>
            {
                var response = await commands.Dispatch(
                    new CreateMealPlanCommand(request.MealPlanId, request.FamilyId, request.WeekStart,
                        request.ResponsibilityDomainId, userId), ct);
                return response.AlreadyExisted
                    ? Results.Ok(response)
                    : Results.Created($"/api/meal-plans/{response.Id}", response);
            })).Produces<CreateMealPlanResponse>(StatusCodes.Status201Created)
            .RequireAuthorization().WithTags("MealPlans");
    }

    internal sealed record CreateMealPlanCommand(
        Guid MealPlanId,
        Guid FamilyId,
        DateOnly WeekStart,
        Guid? ResponsibilityDomainId,
        Guid RequestedByUserId) : ICommand<CreateMealPlanResponse>;

    internal sealed class CreateMealPlanCommandHandler : ICommandHandler<CreateMealPlanCommand, CreateMealPlanResponse>
    {
        private readonly MealPlanningDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;

        public CreateMealPlanCommandHandler(
            MealPlanningDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _household = household;
        }

        public async Task<CreateMealPlanResponse> Handle(
            CreateMealPlanCommand command,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);
            if (!canAccess)
                throw new UnauthorizedAccessException("Access to this family is denied.");

            await _household.RequireWeekStartAsync(command.FamilyId, command.WeekStart, cancellationToken);

            var familyId = FamilyId.From(command.FamilyId);

            var planId = MealPlanId.From(command.MealPlanId);
            var duplicate = await _dbContext.Set<MealPlan>()
                .AnyAsync(mp => mp.Id == planId, cancellationToken);
            if (duplicate)
                throw new InvalidOperationException($"A meal plan with id '{command.MealPlanId}' already exists.");

            var existingPlan = await _dbContext.Set<MealPlan>()
                .FirstOrDefaultAsync(mp => mp.FamilyId == familyId && mp.WeekStart == command.WeekStart, cancellationToken);
            if (existingPlan is not null)
            {
                return new CreateMealPlanResponse(
                    existingPlan.Id.Value,
                    existingPlan.FamilyId.Value,
                    existingPlan.WeekStart,
                    existingPlan.WeekEnd,
                    existingPlan.Status.ToString(),
                    existingPlan.CreatedAtUtc,
                    AlreadyExisted: true);
            }

            var now = DateTime.UtcNow;
            var mealPlan = MealPlan.Create(planId, familyId, command.WeekStart, true, now);

            _dbContext.Set<MealPlan>().Add(mealPlan);

            await _eventLogWriter.WriteAsync([mealPlan], cancellationToken);
            mealPlan.ClearDomainEvents();

            return new CreateMealPlanResponse(
                mealPlan.Id.Value,
                mealPlan.FamilyId.Value,
                mealPlan.WeekStart,
                mealPlan.WeekEnd,
                mealPlan.Status.ToString(),
                mealPlan.CreatedAtUtc);
        }
    }
}
