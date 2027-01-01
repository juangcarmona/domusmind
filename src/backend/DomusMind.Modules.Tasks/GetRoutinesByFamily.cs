using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Tasks;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Tasks.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Tasks;

internal static class GetRoutinesByFamily
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/routines", async (Guid familyId, ICurrentUser currentUser, IQueryDispatcher queries,
            CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await queries.Dispatch(new GetRoutinesByFamilyQuery(familyId, currentUser.UserId.Value), ct);
                return Results.Ok(result);
            }
            catch (TasksException ex)
            {
                return TasksEndpointErrors.Result(ex);
            }
        }).Produces<RoutineListResponse>(StatusCodes.Status200OK).RequireAuthorization().WithTags("Routines");
    }

    internal sealed record GetRoutinesByFamilyQuery(
        Guid FamilyId,
        Guid RequestedByUserId)
        : IQuery<RoutineListResponse>;

    internal sealed class GetRoutinesByFamilyQueryHandler
        : IQueryHandler<GetRoutinesByFamilyQuery, RoutineListResponse>
    {
        private readonly TasksDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;

        public GetRoutinesByFamilyQueryHandler(
            TasksDbContext dbContext,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
            _household = household;
        }

        public async Task<RoutineListResponse> Handle(
            GetRoutinesByFamilyQuery query,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, query.FamilyId, cancellationToken);

            if (!canAccess)
                throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");

            var familyId = FamilyId.From(query.FamilyId);
            var today = await _household.TodayAsync(familyId, cancellationToken);

            var routines = await _dbContext.Set<Routine>()
                .AsNoTracking()
                .Include("_targetMembers")
                .Where(r => r.FamilyId == familyId)
                .OrderBy(r => r.CreatedAtUtc)
                .ToListAsync(cancellationToken);

            var items = routines
                .Select(r => new RoutineListItem(
                    r.Id.Value,
                    r.FamilyId.Value,
                    r.Name.Value,
                    r.Scope.ToString(),
                    r.Color.Value,
                    r.Schedule.Frequency.ToString(),
                    r.Schedule.DaysOfWeek.ToArray(),
                    r.Schedule.DaysOfMonth.ToArray(),
                    r.Schedule.MonthOfYear,
                    r.Schedule.Time,
                    r.Schedule.EndTime,
                    r.TargetMemberIds.Select(x => x.Value).ToArray(),
                    r.StatusOn(today).ToString(),
                    r.AreaId?.Value,
                    r.CreatedAtUtc,
                    r.Schedule.LastDayOfMonth,
                    r.StatusOn(today) == RoutineStatus.Paused ? r.PausedUntil : null,
                    r.Schedule.EndDate,
                    today,
                    r.Exceptions.Where(item => item.OriginalDate >= today && item.ReplacementDate == null)
                        .Select(item => item.OriginalDate).Order().ToArray(), r.CreatedByMemberId,
                    r.Schedule.Reminder is { OwnTimeDate: { } date } reminder && r.EffectiveDate(date) < today
                        ? reminder with { AtItsOwnTime = false, OwnTimeDate = null }
                        : r.Schedule.Reminder,
                    r.Schedule.Reminder?.OwnTimeDate is { } ownDate && r.EffectiveDate(ownDate) >= today
                        ? r.Exceptions.FirstOrDefault(item => item.OriginalDate == ownDate)?.ReplacementTime
                        : null,
                    r.Exceptions.Where(item => item.AtItsOwnTime && item.ReplacementDate >= today)
                        .Select(item => item.OriginalDate).Order().ToArray()))
                .ToList();

            return new RoutineListResponse(items);
        }
    }
}
