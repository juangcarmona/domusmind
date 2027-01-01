using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Temporal;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Family.Persistence;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

internal static class GetWeeklyGrid
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/families/{familyId:guid}/weekly-grid", async (Guid familyId, string? weekStart, Guid? personalMemberId,
            ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            var start = weekStart is not null
                ? DateOnly.ParseExact(weekStart, "yyyy-MM-dd")
                : DateOnly.FromDateTime(DateTime.UtcNow);
            try
            {
                var response = await queries.Dispatch(new GetWeeklyGridQuery(familyId, start, currentUser.UserId.Value, personalMemberId), ct);
                return Results.Ok(response);
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record GetWeeklyGridQuery(
        Guid FamilyId,
        DateOnly WeekStart,
        Guid RequestedByUserId,
        Guid? PersonalMemberId = null) : IQuery<WeeklyGridResponse>;

    internal sealed class GetWeeklyGridQueryHandler
        : IQueryHandler<GetWeeklyGridQuery, WeeklyGridResponse>
    {
        private readonly FamilyDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly ITemporalListReader _lists;
        private readonly IResponsibilityAreaReader _areas;
        private readonly ICalendarPlanReader _plans;
        private readonly ICalendarExternalEntryReader _externalEntries;
        private readonly ITaskReader _taskReader;

        public GetWeeklyGridQueryHandler(
            FamilyDbContext dbContext,
            IFamilyAuthorizationService authorizationService,
            ITemporalListReader lists,
            ITaskReader taskReader,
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
            _taskReader = taskReader;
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

            var family = await _dbContext.Set<FamilyAggregate>()
                .AsNoTracking()
                .Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == familyId, cancellationToken);

            if (family is null)
                throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family not found.");

            var memberNameMap = family.Members.ToDictionary(m => m.Id.Value, m => m.Name.Value);

            // Load any plan whose date range overlaps the requested week; cancelled plans are left out.
            var events = await _plans.GetActivePlansOverlappingAsync(query.FamilyId, weekStart, weekEnd, cancellationToken);

            // A completed task stays on its day, with less emphasis. A cancelled one is not work any more.
            var tasks = (await _taskReader.ListAsync(
                query.FamilyId,
                new TaskListFilter(DueFrom: weekStart, DueTo: weekEnd.AddDays(-1)),
                cancellationToken)).Where(t => t.Status != "Cancelled").ToList();

            var areaNameMap = await _areas.GetNamesAsync(query.FamilyId, cancellationToken);

            var routines = await _taskReader.ListRoutineOccurrencesAsync(query.FamilyId, weekStart, weekEnd.AddDays(-1), cancellationToken);

            // A pet joins plans and has no row (BR-FAMILY-PET-RESTRICTIONS).
            var coordinators = family.Members.Where(m => !m.Role.Equals(MemberRole.Pet)).ToList();
            var rowIds = coordinators.Select(m => m.Id.Value).ToHashSet();
            var memberIds = family.Members.Select(m => m.Id.Value).ToList();
            var privateOwner = family.Members.FirstOrDefault(m => m.Role.Equals(MemberRole.Adult)
                && m.AuthUserId == query.RequestedByUserId && m.Id.Value == query.PersonalMemberId)?.Id.Value;
            var personalMember = coordinators.FirstOrDefault(m => m.AuthUserId == query.RequestedByUserId);
            var selected = coordinators.FirstOrDefault(m => m.Id.Value == query.PersonalMemberId);
            var ownAgenda = selected is not null && selected == personalMember;
            var childAgenda = !ownAgenda && personalMember is { IsManager: true } && selected?.Role.Equals(MemberRole.Child) == true;
            var listOwner = ownAgenda || childAgenda ? query.PersonalMemberId : null;
            var temporalListItems = await _lists.ReadAsync(query.FamilyId, cancellationToken, listOwner, childAgenda);
            // One more day on each side, because an instant can fall on another day in the household's time zone.
            var externalEntries = await _externalEntries.GetEntriesAsync(
                memberIds, weekStart.AddDays(-1), weekEnd.AddDays(1), cancellationToken, privateOwner);
            var externalEntriesByMember = externalEntries
                .Select(e => (e.MemberId, Entry: e, Times: ExternalEntryTimes.For(e.StartsAtUtc, e.EndsAtUtc, e.IsAllDay, family.TimeZoneId)))
                .GroupBy(e => e.MemberId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var days = Enumerable.Range(0, 7)
                .Select(i => weekStart.AddDays(i))
                .ToList();

            var householdRoutines = routines.Where(r => r.Scope == "Household").ToList();
            var memberRoutines = routines.Where(r => r.Scope == "Members").ToList();

            List<WeeklyGridListItem> ListItemsFor(DateOnly day, bool privateItems)
            {
                var dayStartUtc = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var dayEndUtcExclusive = day.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                return temporalListItems.Where(i => i.IsPrivate == privateItems)
                    .Where(i =>
                        (i.DueDate.HasValue && i.DueDate.Value == day)
                        || (i.Reminder.HasValue
                            && i.Reminder.Value.UtcDateTime >= dayStartUtc
                            && i.Reminder.Value.UtcDateTime < dayEndUtcExclusive)
                        || RepeatExpansion.FiresOn(i.Repeat, i.RepeatStartsOn, day))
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
            }

            var sharedCells = days
                .Select(day =>
                {
                    var dayRoutines = householdRoutines
                        .Where(r => r.Date == day)
                        .Select(r => new WeeklyGridRoutineItem(
                            r.RoutineId,
                            r.Name,
                            r.Color,
                            r.Frequency,
                            r.Time.HasValue ? r.Time.Value.ToString("HH:mm") : null,
                            r.EndTime.HasValue ? r.EndTime.Value.ToString("HH:mm") : null,
                            r.Scope, r.OriginalDate, r.Moved))
                        .ToList();

                    // Include calendar events without a participant who has a row: household-wide ones, and those only for a pet,
                    // and whose date range covers this day (multi-day plans appear on each day).
                    var sharedEvents = events
                        .Where(e => !e.ParticipantIds.Any(rowIds.Contains)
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
                                    e.ParticipantIds.Select(p => new ParticipantProjection(p, memberNameMap.GetValueOrDefault(p, "?"))).ToList(),
                                    false,
                                    null,
                                    null,
                                    null,
                                    null,
                                    null);
                        })
                        .ToList();

                    var unassignedTasks = tasks
                        .Where(t => t.AssigneeId == null && t.DueDate == day)
                        .Select(t =>
                        {
                            var (dueDate, dueTime) = TemporalParser.FormatTaskSchedule(t.DueDate, t.DueTime);
                            return new WeeklyGridTaskItem(
                                t.Id,
                                t.Title,
                                dueDate,
                                dueTime,
                                t.Status,
                                t.Color);
                        })
                        .ToList();

                    return new WeeklyGridCell(day.ToString("yyyy-MM-dd"), sharedEvents, unassignedTasks, dayRoutines, ListItemsFor(day, false));
                })
                .ToList();

            var memberRows = coordinators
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
                                .Where(e => e.Times.Covers(day))
                                .OrderBy(e => e.Entry.StartsAtUtc)
                                .Select(e =>
                                {
                                    var (_, entry, times) = e;
                                    return new WeeklyGridEventItem(
                                        entry.Id,
                                        entry.Title,
                                        day.ToString("yyyy-MM-dd"),
                                        times.Time?.ToString("HH:mm"),
                                        times.EndDate?.ToString("yyyy-MM-dd"),
                                        times.EndTime?.ToString("HH:mm"),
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
                                .Where(t => t.AssigneeId == member.Id.Value
                                         && t.DueDate == day)
                                .Select(t =>
                                {
                                    var (dueDate, dueTime) = TemporalParser.FormatTaskSchedule(t.DueDate, t.DueTime);
                                    return new WeeklyGridTaskItem(
                                        t.Id,
                                        t.Title,
                                        dueDate,
                                        dueTime,
                                        t.Status,
                                        t.Color);
                                })
                                .ToList();

                            var cellRoutines = memberRoutines
                                .Where(r => r.AppliesTo(member.Id.Value) && r.Date == day)
                                .Select(r => new WeeklyGridRoutineItem(
                                    r.RoutineId,
                                    r.Name,
                                    r.Color,
                                    r.Frequency,
                                    r.Time.HasValue ? r.Time.Value.ToString("HH:mm") : null,
                                    r.EndTime.HasValue ? r.EndTime.Value.ToString("HH:mm") : null,
                                    r.Scope, r.OriginalDate, r.Moved))
                                .ToList();

                            return new WeeklyGridCell(
                                day.ToString("yyyy-MM-dd"),
                                memberEvents,
                                memberTasks,
                                cellRoutines,
                                member.Id.Value == listOwner ? ListItemsFor(day, true) : []);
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
}
