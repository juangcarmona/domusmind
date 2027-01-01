using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

internal static class GetListDetail
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/shared-lists/{listId:guid}", async (Guid listId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await queries.Dispatch(new Query(listId, user.UserId!.Value), ct));
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces<GetListDetailResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Query(
        Guid ListId,
        Guid RequestedByUserId,
        Guid? ExpectedFamilyId = null) : IQuery<GetListDetailResponse>;

    internal sealed class Handler
        : IQueryHandler<Query, GetListDetailResponse>
    {
        private readonly ListsDbContext _dbContext;
        private readonly IHouseholdReader _household;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly ICalendarPlanReader _plans;
        private readonly IMealPlanWeekReader _mealPlanWeeks;

        public Handler(
            ListsDbContext dbContext,
            IFamilyAuthorizationService authorizationService,
            IMealPlanWeekReader mealPlanWeeks,
            ICalendarPlanReader plans,
            IHouseholdReader household)
        {
            _mealPlanWeeks = mealPlanWeeks;
            _plans = plans;
            _dbContext = dbContext;
            _household = household;
            _authorizationService = authorizationService;
        }

        public async Task<GetListDetailResponse> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var listId = ListId.From(query.ListId);

            var list = await _dbContext.Set<SharedList>()
                .AsNoTracking()
                .Include(l => l.Items)
                .SingleOrDefaultAsync(l => l.Id == listId, cancellationToken);

            if (list is null)
                throw new ListException(ListErrorCode.ListNotFound, "Shared list not found.");

            if (query.ExpectedFamilyId.HasValue && list.FamilyId.Value != query.ExpectedFamilyId.Value)
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, list.FamilyId.Value, cancellationToken);

            if (!canAccess)
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            await _household.RequireReadAsync(list, query.RequestedByUserId, cancellationToken);

            var items = list.Items
                .OrderBy(i => i.Order).ThenBy(i => i.Id.Value)
                .Select(i => new ListItemDetail(
                    i.Id.Value,
                    i.Name.Value,
                    i.Checked,
                    i.Quantity,
                    i.Note,
                    i.Order,
                    i.Importance,
                    i.DueDate,
                    i.Reminder,
                    i.Repeat,
                    i.ItemAreaId,
                    i.TargetMemberId, i.CreatedByMemberId))
                .ToList();

            string? linkedEntityDisplayName = null;
            DateOnly? linkedMealPlanWeekStart = null;
            Guid? linkedPlanId = null;
            if (list.LinkedEntityType == "CalendarEvent" && list.LinkedEntityId.HasValue)
            {
                linkedPlanId = list.LinkedEntityId;
                var calendarEvent = await _plans.FindAnyAsync(list.LinkedEntityId.Value, cancellationToken);
                linkedEntityDisplayName = calendarEvent is not null && calendarEvent.FamilyId == list.FamilyId.Value ? calendarEvent.Title : null;
            }

            if (list.LinkedEntityType == "MealPlan" && list.LinkedEntityId is { } mealPlanId)
            {
                linkedMealPlanWeekStart = await _mealPlanWeeks.FindWeekStartAsync(list.FamilyId.Value, mealPlanId, cancellationToken);
            }

            return new GetListDetailResponse(
                list.Id.Value,
                list.Name.Value,
                list.Kind.Value,
                list.Color,
                list.AreaId?.Value,
                linkedPlanId,
                linkedEntityDisplayName,
                list.UncheckedCount,
                items,
                list.LinkedEntityType,
                list.LinkedEntityId,
                linkedMealPlanWeekStart,
                list.IsArchived, list.CreatedByMemberId, list.Visibility == ListVisibility.Private);
        }
    }
}
