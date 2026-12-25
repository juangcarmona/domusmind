using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Temporal;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Family.GetMemberActivity;

public sealed class GetMemberActivityQueryHandler
    : IQueryHandler<GetMemberActivityQuery, MemberActivityResponse>
{
    private readonly IDomusMindDbContext _dbContext;
    private readonly IFamilyAuthorizationService _authorizationService;
    private readonly ITaskReader _taskReader;

    public GetMemberActivityQueryHandler(
        IDomusMindDbContext dbContext,
        IFamilyAuthorizationService authorizationService,
        ITaskReader taskReader)
    {
        _dbContext = dbContext;
        _authorizationService = authorizationService;
        _taskReader = taskReader;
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
        var family = await _dbContext.Set<Domain.Family.Family>()
            .AsNoTracking()
            .Include(f => f.Members)
            .SingleOrDefaultAsync(f => f.Id == familyId, cancellationToken);

        if (family is null)
            throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family not found.");

        var member = family.Members.SingleOrDefault(m => m.Id == memberId);
        if (member is null)
            throw new FamilyException(FamilyErrorCode.AccessDenied, "Member not found in this family.");

        // Calendar events where member is a participant (load all, filter in-memory)
        var allFamilyEvents = await _dbContext.Set<CalendarEvent>()
            .AsNoTracking()
            .Where(e => e.FamilyId == familyId)
            .OrderBy(e => e.Time.Date)
            .ThenBy(e => e.Time.Time)
            .ToListAsync(cancellationToken);

        var memberEvents = allFamilyEvents
            .Where(e => e.ParticipantIds.Any(p => p.Value == memberId.Value))
            .Select(e =>
            {
                var (date, time, endDate, endTime) = TemporalParser.FormatEventTime(e.Time);
                return new MemberCalendarActivity(
                    e.Id.Value, e.Title.Value, date, time, endDate, endTime, e.Status.ToString());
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
        var allDomains = await _dbContext.Set<ResponsibilityDomain>()
            .AsNoTracking()
            .Where(d => d.FamilyId == familyId)
            .ToListAsync(cancellationToken);

        var responsibilityActivities = allDomains
            .Where(d => (d.PrimaryOwnerId.HasValue && d.PrimaryOwnerId.Value.Value == memberId.Value)
                     || d.SecondaryOwnerIds.Any(s => s.Value == memberId.Value))
            .Select(d =>
            {
                var role = d.PrimaryOwnerId.HasValue && d.PrimaryOwnerId.Value.Value == memberId.Value
                    ? "PrimaryOwner"
                    : "SecondaryOwner";
                return new MemberResponsibilityActivity(d.Id.Value, d.Name.Value, role);
            })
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
