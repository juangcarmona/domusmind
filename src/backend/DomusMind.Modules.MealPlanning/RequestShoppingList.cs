using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Domain.MealPlanning.ValueObjects;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Modules.MealPlanning.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.MealPlanning;

internal static class RequestShoppingList
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/meal-plans/{planId:guid}/shopping-list", (Guid planId, RequestShoppingListRequest request,
            ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
            MealPlanningEndpoint.Execute(currentUser, async userId =>
            {
                var response = await commands.Dispatch(
                    new RequestShoppingListCommand(planId, request.FamilyId, request.ShoppingListName, userId), ct);
                return Results.Created($"/api/shared-lists/{response.ShoppingListId}", response);
            })).Produces<RequestShoppingListResponse>(StatusCodes.Status201Created)
            .RequireAuthorization().WithTags("MealPlans");
    }

    internal sealed record RequestShoppingListCommand(
        Guid MealPlanId,
        Guid FamilyId,
        string? ShoppingListName,
        Guid RequestedByUserId) : ICommand<RequestShoppingListResponse>;

    internal sealed class RequestShoppingListCommandHandler
        : ICommandHandler<RequestShoppingListCommand, RequestShoppingListResponse>
    {
        private readonly MealPlanningDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;
        private readonly IListItemCountReader _listItems;

        public RequestShoppingListCommandHandler(
            MealPlanningDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household,
            IListItemCountReader listItems)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _household = household;
            _listItems = listItems;
        }

        public async Task<RequestShoppingListResponse> Handle(
            RequestShoppingListCommand command,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);
            if (!canAccess)
                throw new UnauthorizedAccessException("Access to this family is denied.");

            var planId = MealPlanId.From(command.MealPlanId);
            var plan = await _dbContext.Set<MealPlan>()
                .Include(mp => mp.MealSlots)
                .FirstOrDefaultAsync(mp => mp.Id == planId, cancellationToken);

            if (plan is null)
                throw new InvalidOperationException($"Meal plan '{command.MealPlanId}' not found.");

            if (plan.FamilyId != FamilyId.From(command.FamilyId))
                throw new InvalidOperationException("Meal plan does not belong to this family.");

            if (!plan.MealSlots.Any(s => s.MealSourceType == MealSourceType.Recipe && s.RecipeId.HasValue))
                throw new InvalidOperationException("Cannot derive a shopping list: no recipe slots are assigned.");

            var actor = await _household.FindMemberByAccountAsync(command.FamilyId, command.RequestedByUserId, cancellationToken);
            if (actor is null || actor.Role == "Pet")
                throw new UnauthorizedAccessException("Access to this family is denied.");

            var now = DateTime.UtcNow;
            var listName = !string.IsNullOrWhiteSpace(command.ShoppingListName)
                ? command.ShoppingListName
                : $"Shopping list - week of {plan.WeekStart:yyyy-MM-dd}";

            var listId = Guid.NewGuid();
            plan.RequestShoppingList(listId, listName, now, actor.Id);

            await _eventLogWriter.WriteAsync([plan], cancellationToken);
            plan.ClearDomainEvents();

            var itemCount = await _listItems.CountAsync(listId, cancellationToken);

            return new RequestShoppingListResponse(
                plan.Id.Value,
                listId,
                listName,
                itemCount);
        }
    }
}
