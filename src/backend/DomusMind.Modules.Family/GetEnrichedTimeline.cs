using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Temporal;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Family.Persistence;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

internal static class GetEnrichedTimeline
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/families/{familyId:guid}/timeline/enriched", async (Guid familyId, string? types, Guid? memberFilter,
            string? from, string? to, string? statuses, ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var typeFilter = string.IsNullOrWhiteSpace(types)
                    ? null
                    : (IReadOnlyCollection<string>)types.Split(',', StringSplitOptions.RemoveEmptyEntries);
                var statusFilter = string.IsNullOrWhiteSpace(statuses)
                    ? null
                    : (IReadOnlyCollection<string>)statuses.Split(',', StringSplitOptions.RemoveEmptyEntries);
                DateOnly? fromDate = from is not null ? DateOnly.ParseExact(from, "yyyy-MM-dd") : null;
                DateOnly? toDate = to is not null ? DateOnly.ParseExact(to, "yyyy-MM-dd") : null;
                var response = await queries.Dispatch(new GetEnrichedTimelineQuery(familyId, typeFilter, memberFilter,
                    fromDate, toDate, statusFilter, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record GetEnrichedTimelineQuery(
        Guid FamilyId,
        IReadOnlyCollection<string>? TypeFilter,
        Guid? MemberFilter,
        DateOnly? From,
        DateOnly? To,
        IReadOnlyCollection<string>? StatusFilter,
        Guid RequestedByUserId) : IQuery<EnrichedTimelineResponse>;

    internal sealed class GetEnrichedTimelineQueryHandler
        : IQueryHandler<GetEnrichedTimelineQuery, EnrichedTimelineResponse>
    {
        private readonly FamilyDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly ICalendarPlanReader _plans;
        private readonly ITaskReader _taskReader;

        public GetEnrichedTimelineQueryHandler(
            FamilyDbContext dbContext,
            IFamilyAuthorizationService authorizationService,
            ITaskReader taskReader,
            ICalendarPlanReader plans)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
            _taskReader = taskReader;
            _plans = plans;
        }

        public async Task<EnrichedTimelineResponse> Handle(
            GetEnrichedTimelineQuery query,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, query.FamilyId, cancellationToken);
            if (!canAccess)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

            var familyId = FamilyId.From(query.FamilyId);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            // --- Load all three sources ---
            var calendarEvents = await _plans.GetPlansAsync(query.FamilyId, cancellationToken);

            var tasks = await _taskReader.ListAsync(query.FamilyId, new TaskListFilter(), cancellationToken);
            var routines = await _taskReader.ListRoutinesAsync(query.FamilyId, cancellationToken);

            // Resolve member names for participant projection
            var familyForNames = await _dbContext
                .Set<FamilyAggregate>()
                .AsNoTracking()
                .Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == familyId, cancellationToken);

            var memberNameMap = familyForNames?.Members
                .ToDictionary(m => m.Id.Value, m => m.Name.Value)
                ?? new Dictionary<Guid, string>();

            // --- Build raw entries ---
            var calendarEntries = calendarEvents.Select(e =>
            {
                var participants = e.ParticipantIds
                    .Select(p => new ParticipantProjection(
                        p,
                        memberNameMap.GetValueOrDefault(p, "?")))
                    .ToList();
                var (date, _, _, _) = e.Format();
                return new EnrichedTimelineEntry(
                    e.Id,
                    "CalendarEvent",
                    e.Title,
                    date,
                    e.Status,
                    ComputePriority(e.Date, today),
                    ComputeGroup(e.Date, today),
                    e.Date < today,
                    false,
                    null,
                    participants.Count > 0 ? participants : null,
                    e.Color,
                    e.AreaId);
            });

            var taskEntries = tasks.Select(t =>
            {
                var (dueDate, dueTime) = TemporalParser.FormatTaskSchedule(t.DueDate, t.DueTime);
                return new EnrichedTimelineEntry(
                    t.Id,
                    "Task",
                    t.Title,
                    dueDate,
                    t.Status,
                    ComputePriority(t.DueDate, today),
                    ComputeGroup(t.DueDate, today),
                    t.DueDate.HasValue && t.DueDate.Value < today && t.Status == "Pending",
                    !t.AssigneeId.HasValue,
                    t.AssigneeId,
                    null,
                    t.Color,
                    t.AreaId,
                    dueTime,
                    t.Description, t.CreatedByMemberId);
            });

            var routineEntries = routines.Select(r => new EnrichedTimelineEntry(
                r.Id,
                "Routine",
                r.Name,
                null,
                r.Status,
                "Low",
                "Undated",
                false,
                false,
                null,
                null,
                r.Color,
                r.AreaId));

            var allEntries = calendarEntries.Concat(taskEntries).Concat(routineEntries).ToList();

            // --- Apply filters ---
            if (query.TypeFilter is { Count: > 0 })
                allEntries = allEntries.Where(e => query.TypeFilter.Contains(e.EntryType)).ToList();

            if (query.MemberFilter.HasValue)
            {
                var memberId = query.MemberFilter.Value;
                var memberCalendarEventIds = calendarEvents
                    .Where(e => e.ParticipantIds.Any(p => p == memberId))
                    .Select(e => e.Id)
                    .ToHashSet();

                allEntries = allEntries.Where(e =>
                    (e.EntryType == "CalendarEvent" && memberCalendarEventIds.Contains(e.EntryId)) ||
                    (e.EntryType == "Task" && e.AssigneeId == memberId) ||
                    e.EntryType == "Routine").ToList();
            }

            if (query.From.HasValue)
                allEntries = allEntries.Where(e => e.EffectiveDate is null || string.Compare(e.EffectiveDate, query.From.Value.ToString("yyyy-MM-dd"), StringComparison.Ordinal) >= 0).ToList();

            if (query.To.HasValue)
                allEntries = allEntries.Where(e => e.EffectiveDate is null || string.Compare(e.EffectiveDate, query.To.Value.ToString("yyyy-MM-dd"), StringComparison.Ordinal) <= 0).ToList();

            if (query.StatusFilter is { Count: > 0 })
                allEntries = allEntries.Where(e => query.StatusFilter.Contains(e.Status)).ToList();

            // --- Group and sort ---
            var groupOrder = new[] { "Overdue", "Today", "Tomorrow", "ThisWeek", "Later", "Undated" };

            var groups = allEntries
                .GroupBy(e => e.Group)
                .OrderBy(g => Array.IndexOf(groupOrder, g.Key))
                .Select(g => new TimelineGroup(
                    g.Key,
                    g.OrderBy(e => e.EffectiveDate is null ? 1 : 0)
                     .ThenBy(e => e.EffectiveDate)
                     .ThenBy(e => e.Title)
                     .ToList()))
                .ToList();

            return new EnrichedTimelineResponse(groups, allEntries.Count);
        }

        private static string ComputePriority(DateOnly? effectiveDate, DateOnly today)
        {
            if (!effectiveDate.HasValue) return "Low";
            var date = effectiveDate.Value;
            if (date < today) return "High";
            if (date == today) return "High";
            if (date == today.AddDays(1)) return "Medium";
            if (date <= today.AddDays(7)) return "Medium";
            return "Low";
        }

        private static string ComputeGroup(DateOnly? effectiveDate, DateOnly today)
        {
            if (!effectiveDate.HasValue) return "Undated";
            var date = effectiveDate.Value;
            if (date < today) return "Overdue";
            if (date == today) return "Today";
            if (date == today.AddDays(1)) return "Tomorrow";
            if (date <= today.AddDays(7)) return "ThisWeek";
            return "Later";
        }
    }
}
