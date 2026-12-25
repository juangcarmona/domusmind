using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Temporal;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Family;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Family.GetWeeklyGrid;

public sealed class GetWeeklyGridQueryHandler
    : IQueryHandler<GetWeeklyGridQuery, WeeklyGridResponse>
{
    private readonly IDomusMindDbContext _dbContext;
    private readonly IFamilyAuthorizationService _authorizationService;
    private readonly ITemporalListReader _lists;
    private readonly IResponsibilityAreaReader _areas;
    private readonly ICalendarPlanReader _plans;
    private readonly ICalendarExternalEntryReader _externalEntries;

    public GetWeeklyGridQueryHandler(
        IDomusMindDbContext dbContext,
        IFamilyAuthorizationService authorizationService,
        ITemporalListReader lists,
        IResponsibilityAreaReader areas,
        ICalendarPlanReader plans,
        ICalendarExternalEntryReader externalEntries)
    {
        _dbContext = dbContext;
        _authorizationService = authorizationService;
        _lists = lists;
        _areas = areas;
        _plans = plans;
        _externalEntries = externalEntries;
    }

    public async Task<WeeklyGridResponse> Handle(
        GetWeeklyGridQuery query,
        CancellationToken cancellationToken)
    {
        var canAccess = await _authorizationService.CanAccessFamilyAsync(
            query.RequestedByUserId,
            query.FamilyId,
            cancellationToken);

        if (!canAccess)
            throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

        var familyId = FamilyId.From(query.FamilyId);

        var weekStart = query.WeekStart;
        var weekEnd = weekStart.AddDays(7);

        var family = await _dbContext.Set<DomusMind.Domain.Family.Family>()
            .AsNoTracking()
            .Include(f => f.Members)
            .SingleOrDefaultAsync(f => f.Id == familyId, cancellationToken);

        if (family is null)
            throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family not found.");

        var memberNameMap = family.Members.ToDictionary(m => m.Id.Value, m => m.Name.Value);

        // Load any plan whose date range overlaps the requested week; cancelled plans are left out.
        var events = await _plans.GetActivePlansOverlappingAsync(query.FamilyId, weekStart, weekEnd, cancellationToken);

        var tasks = await _dbContext.Set<HouseholdTask>()
            .AsNoTracking()
            .Where(t => t.FamilyId == familyId
                     && t.Schedule.Kind != Domain.Tasks.ValueObjects.TaskScheduleKind.None
                     && t.Schedule.Date >= weekStart
                     && t.Schedule.Date < weekEnd
                     && t.Status == HouseholdTaskStatus.Pending)
            .ToListAsync(cancellationToken);

        var temporalListItems = await _lists.ReadAsync(query.FamilyId, cancellationToken);

        var areaNameMap = await _areas.GetNamesAsync(query.FamilyId, cancellationToken);

        var routines = await _dbContext.Set<Routine>()
            .AsNoTracking()
            .Include("_targetMembers")
            .Where(r => r.FamilyId == familyId
                     && r.Status == RoutineStatus.Active)
            .ToListAsync(cancellationToken);

        var memberIds = family.Members.Select(m => m.Id.Value).ToList();
        var externalEntries = await _externalEntries.GetEntriesAsync(memberIds, weekStart, weekEnd, cancellationToken);
        var externalEntriesByMember = externalEntries
            .GroupBy(e => e.MemberId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var days = Enumerable.Range(0, 7)
            .Select(i => weekStart.AddDays(i))
            .ToList();

        var householdRoutines = routines.Where(r => r.Scope == RoutineScope.Household).ToList();
        var memberRoutines = routines.Where(r => r.Scope == RoutineScope.Members).ToList();

        var sharedCells = days
            .Select(day =>
            {
                var dayRoutines = householdRoutines
                    .Where(r => r.Schedule.OccursOn(day))
                    .Select(r => new WeeklyGridRoutineItem(
                        r.Id.Value,
                        r.Name.Value,
                        r.Kind.ToString(),
                        r.Color.Value,
                        r.Schedule.Frequency.ToString(),
                        r.Schedule.Time.HasValue ? r.Schedule.Time.Value.ToString("HH:mm") : null,
                        r.Schedule.EndTime.HasValue ? r.Schedule.EndTime.Value.ToString("HH:mm") : null,
                        r.Scope.ToString()))
                    .ToList();

                // Include calendar events that have no participants (household-wide)
                // and whose date range covers this day (multi-day plans appear on each day).
                var sharedEvents = events
                    .Where(e => !e.ParticipantIds.Any()
                             && e.Date <= day
                             && (e.EndDate.HasValue ? e.EndDate.Value >= day : e.Date == day))
                    .Select(e =>
                    {
                        var (date, time, endDate, endTime) = e.Format();
                        return new WeeklyGridEventItem(
                            e.Id,
                            e.Title,
                            date,
                            time,
                            endDate,
                            endTime,
                            e.Status,
                            e.Color,
                                [],
                                false,
                                null,
                                null,
                                null,
                                null,
                                null);
                    })
                    .ToList();

                var unassignedTasks = tasks
                    .Where(t => t.AssigneeId == null && t.Schedule.Date == day)
                    .Select(t =>
                    {
                        var (dueDate, dueTime) = TemporalParser.FormatTaskSchedule(t.Schedule);
                        return new WeeklyGridTaskItem(
                            t.Id.Value,
                            t.Title.Value,
                            dueDate,
                            dueTime,
                            t.Status.ToString(),
                            t.Color.Value);
                    })
                    .ToList();

                var dayStartUtc = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var dayEndUtcExclusive = day.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

                var dayListItems = temporalListItems
                    .Where(i =>
                        (i.DueDate.HasValue && i.DueDate.Value == day)
                        || (i.Reminder.HasValue
                            && i.Reminder.Value.UtcDateTime >= dayStartUtc
                            && i.Reminder.Value.UtcDateTime < dayEndUtcExclusive)
                        || RepeatExpansion.FiresInWindow(i.Repeat, day, day))
                    .OrderBy(i => i.Checked)
                    .ThenByDescending(i => i.Importance)
                    .ThenBy(i => i.Title)
                    .Select(i => new WeeklyGridListItem(
                        i.ListId,
                        i.ListName,
                        i.ListColor,
                        i.ItemId,
                        i.Title,
                        i.Note,
                        i.Checked,
                        i.Importance,
                        i.DueDate?.ToString("yyyy-MM-dd"),
                        i.Reminder?.ToString("O"),
                        i.Repeat,
                        i.ItemAreaId,
                        i.ItemAreaId.HasValue ? areaNameMap.GetValueOrDefault(i.ItemAreaId.Value) : null,
                        i.TargetMemberId,
                        i.TargetMemberId.HasValue ? memberNameMap.GetValueOrDefault(i.TargetMemberId.Value) : null))
                    .ToList();

                return new WeeklyGridCell(day.ToString("yyyy-MM-dd"), sharedEvents, unassignedTasks, dayRoutines, dayListItems);
            })
            .ToList();

        var memberRows = family.Members
            .OrderBy(m => m.BirthDate.HasValue ? 0 : 1)
            .ThenBy(m => m.BirthDate)
            .ThenBy(m => m.Name.Value)
            .Select(member =>
            {
                var memberExternalEntries = externalEntriesByMember
                    .GetValueOrDefault(member.Id.Value, []);

                var cells = days
                    .Select(day =>
                    {
                        var memberEvents = events
                            .Where(e => e.Date <= day
                                     && (e.EndDate.HasValue ? e.EndDate.Value >= day : e.Date == day)
                                     && e.ParticipantIds.Any(p => p == member.Id.Value))
                            .Select(e =>
                            {
                                var participants = e.ParticipantIds
                                    .Select(p => new ParticipantProjection(
                                        p,
                                        memberNameMap.GetValueOrDefault(p, "?")))
                                    .ToList();

                                var (date, time, endDate, endTime) = e.Format();
                                return new WeeklyGridEventItem(
                                    e.Id,
                                    e.Title,
                                    date,
                                    time,
                                    endDate,
                                    endTime,
                                    e.Status,
                                    e.Color,
                                        participants,
                                        false,
                                        null,
                                        null,
                                        null,
                                        null,
                                        null);
                            })
                            .ToList();

                        var memberExternalEvents = memberExternalEntries
                            .Where(entry =>
                            {
                                var startDate = DateOnly.FromDateTime(entry.StartsAtUtc);
                                var endDate = DateOnly.FromDateTime(entry.EndsAtUtc ?? entry.StartsAtUtc);
                                return startDate <= day && endDate >= day;
                            })
                            .OrderBy(entry => entry.StartsAtUtc)
                            .Select(entry =>
                            {
                                var date = day.ToString("yyyy-MM-dd");
                                var time = entry.IsAllDay ? null : entry.StartsAtUtc.ToString("HH:mm");
                                var endDate = entry.EndsAtUtc.HasValue
                                    ? DateOnly.FromDateTime(entry.EndsAtUtc.Value).ToString("yyyy-MM-dd")
                                    : null;
                                var endTime = entry.IsAllDay || !entry.EndsAtUtc.HasValue
                                    ? null
                                    : entry.EndsAtUtc.Value.ToString("HH:mm");

                                return new WeeklyGridEventItem(
                                    entry.Id,
                                    entry.Title,
                                    date,
                                    time,
                                    endDate,
                                    endTime,
                                    entry.Status,
                                    "#64748B",
                                    [],
                                    true,
                                    "external_calendar",
                                    entry.ProviderLabel,
                                        entry.OpenInProviderUrl,
                                        entry.CalendarName,
                                        entry.Location);
                            })
                            .ToList();

                        memberEvents.AddRange(memberExternalEvents);
                        memberEvents = memberEvents
                            .OrderBy(e => e.Time is null ? 1 : 0)
                            .ThenBy(e => e.Time)
                            .ThenBy(e => e.Title)
                            .ToList();

                        var memberTasks = tasks
                            .Where(t => t.AssigneeId?.Value == member.Id.Value
                                     && t.Schedule.Date == day)
                            .Select(t =>
                            {
                                var (dueDate, dueTime) = TemporalParser.FormatTaskSchedule(t.Schedule);
                                return new WeeklyGridTaskItem(
                                    t.Id.Value,
                                    t.Title.Value,
                                    dueDate,
                                    dueTime,
                                    t.Status.ToString(),
                                    t.Color.Value);
                            })
                            .ToList();

                        var cellRoutines = memberRoutines
                            .Where(r => r.AppliesTo(member.Id) && r.Schedule.OccursOn(day))
                            .Select(r => new WeeklyGridRoutineItem(
                                r.Id.Value,
                                r.Name.Value,
                                r.Kind.ToString(),
                                r.Color.Value,
                                r.Schedule.Frequency.ToString(),
                                r.Schedule.Time.HasValue ? r.Schedule.Time.Value.ToString("HH:mm") : null,
                                r.Schedule.EndTime.HasValue ? r.Schedule.EndTime.Value.ToString("HH:mm") : null,
                                r.Scope.ToString()))
                            .ToList();

                        return new WeeklyGridCell(
                            day.ToString("yyyy-MM-dd"),
                            memberEvents,
                            memberTasks,
                            cellRoutines,
                            []);
                    })
                    .ToList();

                return new WeeklyGridMember(
                    member.Id.Value,
                    member.Name.Value,
                    member.Role.Value,
                    cells);
            })
            .ToList();

        return new WeeklyGridResponse(
            weekStart.ToString("yyyy-MM-dd"),
            weekEnd.AddDays(-1).ToString("yyyy-MM-dd"),
            memberRows,
            sharedCells);
    }
}
