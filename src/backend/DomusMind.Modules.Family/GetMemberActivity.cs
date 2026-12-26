using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Temporal;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Family.Persistence;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

internal static class GetMemberActivity
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/families/{familyId:guid}/members/{memberId:guid}/activity", async (Guid familyId, Guid memberId, ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await queries.Dispatch(new GetMemberActivityQuery(familyId, memberId, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record GetMemberActivityQuery(
        Guid FamilyId,
        Guid MemberId,
        Guid RequestedByUserId) : IQuery<MemberActivityResponse>;

    internal sealed class GetMemberActivityQueryHandler
        : IQueryHandler<GetMemberActivityQuery, MemberActivityResponse>
    {
        private readonly FamilyDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IResponsibilityAreaReader _areas;
        private readonly ICalendarPlanReader _plans;
        private readonly ITaskReader _taskReader;

        public GetMemberActivityQueryHandler(
            FamilyDbContext dbContext,
            IFamilyAuthorizationService authorizationService,
            IResponsibilityAreaReader areas,
            ITaskReader taskReader,
            ICalendarPlanReader plans)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
            _areas = areas;
            _taskReader = taskReader;
            _plans = plans;
        }

        public async Task<MemberActivityResponse> Handle(
            GetMemberActivityQuery query,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, query.FamilyId, cancellationToken);
            if (!canAccess)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

            var familyId = FamilyId.From(query.FamilyId);
            var memberId = MemberId.From(query.MemberId);

            // Confirm the member belongs to this family
            var family = await _dbContext.Set<FamilyAggregate>()
                .AsNoTracking()
                .Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == familyId, cancellationToken);

            if (family is null)
                throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family not found.");

            var member = family.Members.SingleOrDefault(m => m.Id == memberId);
            if (member is null)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Member not found in this family.");

            // Calendar events where member is a participant (load all, filter in-memory)
            var allFamilyEvents = await _plans.GetPlansAsync(query.FamilyId, cancellationToken);

            var memberEvents = allFamilyEvents
                .Where(e => e.ParticipantIds.Any(p => p == memberId.Value))
                .Select(e =>
                {
                    var (date, time, endDate, endTime) = e.Format();
                    return new MemberCalendarActivity(
                        e.Id, e.Title, date, time, endDate, endTime, e.Status);
                })
                .ToList();

            // Tasks assigned to the member
            var memberTasks = await _taskReader.ListAsync(
                query.FamilyId, new TaskListFilter(AssigneeId: query.MemberId), cancellationToken);

            var taskActivities = memberTasks
                .OrderBy(t => t.DueDate)
                .ThenBy(t => t.DueTime)
                .Select(t =>
                {
                    var (dueDate, dueTime) = TemporalParser.FormatTaskSchedule(t.DueDate, t.DueTime);
                    return new MemberTaskActivity(t.Id, t.Title, dueDate, dueTime, t.Status);
                })
                .ToList();

            // Responsibility domains where member is primary or secondary owner (load all, filter in-memory)
            var responsibilityActivities = (await _areas.GetAssignmentsAsync(query.FamilyId, query.MemberId, cancellationToken))
                .Select(d => new MemberResponsibilityActivity(d.AreaId, d.Name, d.Role))
                .OrderBy(r => r.DomainName)
                .ToList();

            return new MemberActivityResponse(
                member.Id.Value,
                member.Name.Value,
                memberEvents,
                taskActivities,
                responsibilityActivities);
        }
    }
}
