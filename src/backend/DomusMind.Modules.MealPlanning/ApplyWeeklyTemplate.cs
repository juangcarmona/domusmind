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

internal static class ApplyWeeklyTemplate
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/meal-plans/apply-template", (ApplyWeeklyTemplateRequest request,
            ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
            MealPlanningEndpoint.Execute(currentUser, async userId =>
            {
                var response = await commands.Dispatch(
                    new ApplyWeeklyTemplateCommand(request.MealPlanId, request.FamilyId, request.WeekStart,
                        request.TemplateId, userId), ct);
                return response.AlreadyExisted
                    ? Results.Ok(response)
                    : Results.Created($"/api/meal-plans/{response.MealPlanId}", response);
            })).Produces<ApplyWeeklyTemplateResponse>(StatusCodes.Status201Created)
            .RequireAuthorization().WithTags("MealPlans");
    }

    internal sealed record ApplyWeeklyTemplateCommand(
        Guid MealPlanId,
        Guid FamilyId,
        DateOnly WeekStart,
        Guid TemplateId,
        Guid RequestedByUserId) : ICommand<ApplyWeeklyTemplateResponse>;

    internal sealed class ApplyWeeklyTemplateCommandHandler
        : ICommandHandler<ApplyWeeklyTemplateCommand, ApplyWeeklyTemplateResponse>
    {
        private readonly MealPlanningDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;

        public ApplyWeeklyTemplateCommandHandler(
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

        public async Task<ApplyWeeklyTemplateResponse> Handle(
            ApplyWeeklyTemplateCommand command,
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
                .Include(mp => mp.MealSlots)
                .FirstOrDefaultAsync(mp => mp.FamilyId == familyId && mp.WeekStart == command.WeekStart, cancellationToken);
            if (existingPlan is not null)
            {
                return new ApplyWeeklyTemplateResponse(
                    existingPlan.Id.Value,
                    existingPlan.FamilyId.Value,
                    existingPlan.WeekStart,
                    existingPlan.WeekEnd,
                    command.TemplateId,
                    existingPlan.MealSlots.Count,
                    existingPlan.Status.ToString(),
                    AlreadyExisted: true);
            }

            var templateId = WeeklyTemplateId.From(command.TemplateId);
            var template = await _dbContext.Set<WeeklyTemplate>()
                .Include(t => t.MealSlotTemplates)
                .FirstOrDefaultAsync(t => t.Id == templateId, cancellationToken);
            if (template is null)
                throw new InvalidOperationException($"Weekly template '{command.TemplateId}' not found.");
            if (template.FamilyId != familyId)
                throw new InvalidOperationException("Template does not belong to this family.");

            var recipeIds = template.MealSlotTemplates.Where(slot => slot.RecipeId is not null).Select(slot => slot.RecipeId!.Value).Distinct().ToArray();
            var known = await _dbContext.Set<Recipe>().CountAsync(recipe => recipe.FamilyId == familyId && recipeIds.Contains(recipe.Id), cancellationToken);
            if (known != recipeIds.Length)
                throw new InvalidOperationException("The template uses a recipe that is no longer in the library.");

            var now = DateTime.UtcNow;
            var mealPlan = MealPlan.CreateFromTemplate(planId, familyId, command.WeekStart, template, now);

            _dbContext.Set<MealPlan>().Add(mealPlan);

            await _eventLogWriter.WriteAsync([mealPlan], cancellationToken);
            mealPlan.ClearDomainEvents();

            return new ApplyWeeklyTemplateResponse(
                mealPlan.Id.Value,
                mealPlan.FamilyId.Value,
                mealPlan.WeekStart,
                mealPlan.WeekEnd,
                template.Id.Value,
                mealPlan.MealSlots.Count,
                mealPlan.Status.ToString());
        }
    }
}
