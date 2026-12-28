using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Temporal;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Calendar;

internal static class GetFamilyTimeline
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/events", async (Guid familyId, string? from, string? to, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            try
            {
                DateOnly? fromDate = from is not null ? DateOnly.ParseExact(from, "yyyy-MM-dd") : null;
                DateOnly? toDate = to is not null ? DateOnly.ParseExact(to, "yyyy-MM-dd") : null;
                return Results.Ok(await queries.Dispatch(new Query(familyId, fromDate, toDate, user.UserId!.Value), ct));
            }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.Events)
        .Produces<FamilyTimelineResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Query(
        Guid FamilyId,
        DateOnly? From,
        DateOnly? To,
        Guid RequestedByUserId)
        : IQuery<FamilyTimelineResponse>;

    internal sealed class Handler
        : IQueryHandler<Query, FamilyTimelineResponse>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IHouseholdReader _household;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly ITemporalListReader _lists;

        public Handler(
            CalendarDbContext dbContext,
            IHouseholdReader household,
            IFamilyAuthorizationService authorizationService,
            ITemporalListReader lists)
        {
            _dbContext = dbContext;
            _household = household;
            _authorizationService = authorizationService;
            _lists = lists;
        }

        public async Task<FamilyTimelineResponse> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, query.FamilyId, cancellationToken);

            if (!canAccess)
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Access to this family is denied.");

            var familyId = FamilyId.From(query.FamilyId);

            var eventsQuery = _dbContext
                .Set<Domain.Calendar.CalendarEvent>()
                .AsNoTracking()
                .Where(e => e.FamilyId == familyId);

            if (query.From.HasValue)
                eventsQuery = eventsQuery.Where(e => e.Time.Date >= query.From.Value);

            if (query.To.HasValue)
                eventsQuery = eventsQuery.Where(e => e.Time.Date <= query.To.Value);

            var events = await eventsQuery
                .OrderBy(e => e.Time.Date)
                .ThenBy(e => e.Time.Time)
                .ToListAsync(cancellationToken);

            var householdMembers = await _household.GetMembersAsync(familyId.Value, cancellationToken);
            var memberNameMap = householdMembers?.ToDictionary(m => m.Id, m => m.Name)
                ?? new Dictionary<Guid, string>();

            var items = events
                .Select(e =>
                {
                    var participants = e.ParticipantIds
                        .Select(p => new ParticipantProjection(
                            p.Value,
                            memberNameMap.GetValueOrDefault(p.Value, "?")))
                        .ToList();
                    var (date, time, endDate, endTime) = CalendarTime.FormatEventTime(e.Time);
                    return new FamilyTimelineEventItem(
                        e.Id.Value,
                        e.Title.Value,
                        date,
                        time,
                        endDate,
                        endTime,
                        e.Status.ToString(),
                        e.Color.Value,
                        e.AreaId?.Value,
                        e.ParticipantIds.Select(p => p.Value).ToList(),
                        participants);
                })
                .ToList();

            // Temporal list items: items with dueDate, reminder, or repeat-only in the requested window.
            // Repeat-only items are filtered in memory using RepeatExpansion.
            var listItemsQuery = (await _lists.ReadAsync(query.FamilyId, cancellationToken)).AsEnumerable();

            if (query.From.HasValue)
            {
                var fromDate = query.From.Value;
                var fromUtc = new DateTimeOffset(fromDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
                listItemsQuery = listItemsQuery.Where(i =>
                    (i.DueDate.HasValue && i.DueDate >= fromDate) ||
                    (i.Reminder.HasValue && !i.DueDate.HasValue && i.Reminder >= fromUtc) ||
                    (!i.DueDate.HasValue && !i.Reminder.HasValue && i.Repeat != null));
            }

            if (query.To.HasValue)
            {
                var toDate = query.To.Value;
                var toUtc = new DateTimeOffset(toDate.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);
                listItemsQuery = listItemsQuery.Where(i =>
                    (i.DueDate.HasValue && i.DueDate <= toDate) ||
                    (i.Reminder.HasValue && !i.DueDate.HasValue && i.Reminder <= toUtc) ||
                    (!i.DueDate.HasValue && !i.Reminder.HasValue && i.Repeat != null));
            }

            var allListItems = listItemsQuery
                .OrderBy(i => i.DueDate)
                .ThenBy(i => i.Reminder)
                .ToList();

            var windowFrom = query.From ?? DateOnly.FromDateTime(DateTime.UtcNow);
            var windowTo = query.To ?? windowFrom;

            var timelineListItems = allListItems
                .Where(i =>
                {
                    if (i.DueDate.HasValue || i.Reminder.HasValue) return true;
                    // Repeat-only: filter in memory
                    return RepeatExpansion.FiresInWindow(i.Repeat, windowFrom, windowTo);
                })
                .Select(i => new FamilyTimelineListItem(
                    i.ListId,
                    i.ListName,
                    i.ItemId,
                    i.Title,
                    i.DueDate?.ToString("yyyy-MM-dd"),
                    i.Reminder?.ToString("o"),
                    i.Checked,
                    i.Importance))
                .ToList();

            var notesQuery = _dbContext.Set<TimelineNote>().AsNoTracking().Where(x => x.FamilyId == familyId);
            if (query.From.HasValue) notesQuery = notesQuery.Where(x => x.Date >= query.From.Value);
            if (query.To.HasValue) notesQuery = notesQuery.Where(x => x.Date <= query.To.Value);
            var noteRecords = await notesQuery.OrderBy(x => x.Date).ThenBy(x => x.CreatedAtUtc)
                .ToListAsync(cancellationToken);
            var notes = noteRecords.Select(x => new FamilyTimelineNoteItem(x.Id.Value, x.Text,
                x.Date.ToString("yyyy-MM-dd"), x.CreatedAtUtc)).ToArray();

            return new FamilyTimelineResponse(items, timelineListItems, notes);
        }
    }
}
