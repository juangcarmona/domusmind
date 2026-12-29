using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Temporal;
using DomusMind.Domain.Calendar.ExternalConnections;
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

internal static class GetMemberAgenda
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/members/{memberId:guid}/agenda", async (Guid familyId, Guid memberId, string? from, string? to, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            try { return Results.Ok(await queries.Dispatch(new Query(familyId, memberId, from, to, user.UserId!.Value), ct)); }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.MemberAgenda)
        .Produces<MemberAgendaResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Query(
        Guid FamilyId,
        Guid MemberId,
        string? From,
        string? To,
        Guid RequestedByUserId)
        : IQuery<MemberAgendaResponse>;

    internal sealed class Handler
        : IQueryHandler<Query, MemberAgendaResponse>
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

        public async Task<MemberAgendaResponse> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, query.FamilyId, cancellationToken);

            if (!canAccess)
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Access to this family is denied.");

            var memberId = MemberId.From(query.MemberId);
            if (!await _household.HasMemberAsync(query.FamilyId, query.MemberId, cancellationToken))
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Access to this member agenda is denied.");

            var now = DateTime.UtcNow;

            DateTime windowStart = query.From is not null
                ? DateTime.SpecifyKind(DateTime.Parse(query.From), DateTimeKind.Utc)
                : now.Date;

            DateTime windowEnd = query.To is not null
                ? DateTime.SpecifyKind(DateTime.Parse(query.To), DateTimeKind.Utc).AddDays(1).AddSeconds(-1)
                : now.Date.AddDays(1).AddSeconds(-1);

            var items = new List<MemberAgendaItem>();

            // Native events where member is a participant.
            // ParticipantIds is stored as JSON, so we load all family events and filter in memory.
            var familyEvents = await _dbContext
                .Set<CalendarEvent>()
                .AsNoTracking()
                .Where(e => e.FamilyId == FamilyId.From(query.FamilyId) &&
                            e.Status != EventStatus.Cancelled)
                .ToListAsync(cancellationToken);

            var events = familyEvents.Where(e => e.ParticipantIds.Contains(memberId)).ToList();

            foreach (var evt in events)
            {
                var startsAt = evt.Time.Time.HasValue
                    ? evt.Time.Date.ToDateTime(evt.Time.Time.Value, DateTimeKind.Utc)
                    : evt.Time.Date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var endsAt = evt.Time.EndDate.HasValue
                    ? (evt.Time.EndTime.HasValue
                        ? (DateTime?)evt.Time.EndDate.Value.ToDateTime(evt.Time.EndTime.Value, DateTimeKind.Utc)
                        : evt.Time.EndDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc))
                    : null;

                if (startsAt > windowEnd || (endsAt.HasValue && endsAt.Value < windowStart))
                    continue;

                items.Add(new MemberAgendaItem(
                    "event",
                    evt.Title.Value,
                    startsAt,
                    endsAt,
                    !evt.Time.Time.HasValue,
                    evt.Status.ToString().ToLowerInvariant(),
                    false,
                    evt.Id.Value,
                    null, null, null, null, null, null, null, null,
                    null, null, null,
                    null, null,
                    null, null, null, null));
            }

            // External calendar entries
            var activeConnectionIds = await _dbContext
                .Set<ExternalCalendarConnection>()
                .AsNoTracking()
                .Where(c => c.MemberId == memberId && c.Status != ExternalCalendarConnectionStatus.Disconnected)
                .Select(c => c.Id.Value)
                .ToListAsync(cancellationToken);

            if (activeConnectionIds.Count > 0)
            {
                // Load feeds for these connections
                var feedsByConnection = await _dbContext
                    .Set<ExternalCalendarConnection>()
                    .AsNoTracking()
                    .Include(c => c.Feeds)
                    .Where(c => activeConnectionIds.Contains(c.Id.Value))
                    .ToListAsync(cancellationToken);

                var selectedFeedIds = feedsByConnection
                    .SelectMany(c => c.Feeds.Where(f => f.IsSelected).Select(f => f.Id))
                    .ToHashSet();

                // Build lookup for provider info
                var connectionLookup = feedsByConnection.ToDictionary(c => c.Id.Value);

                var externalEntries = await _dbContext
                    .Set<ExternalCalendarEntry>()
                    .AsNoTracking()
                    .Where(e => selectedFeedIds.Contains(e.FeedId) &&
                                !e.IsDeleted &&
                                e.StartsAtUtc <= windowEnd &&
                                (e.EndsAtUtc == null || e.EndsAtUtc >= windowStart))
                    .OrderBy(e => e.StartsAtUtc)
                    .ToListAsync(cancellationToken);

                foreach (var entry in externalEntries)
                {
                    if (!connectionLookup.TryGetValue(entry.ConnectionId, out var conn)) continue;
                    var feed = conn.Feeds.FirstOrDefault(f => f.Id == entry.FeedId && f.IsSelected);
                    if (feed is null || !ExternalCalendarDisclosure.IsWithinRecordedWindow(entry, feed)) continue;
                    var reducedTitle = ExternalCalendarDisclosure.ReducedTitle(entry, feed);
                    var busyOnly = reducedTitle is not null;
                    items.Add(new MemberAgendaItem(
                        "external-calendar-entry",
                        reducedTitle ?? entry.Title,
                        entry.StartsAtUtc,
                        entry.EndsAtUtc,
                        entry.IsAllDay,
                        busyOnly ? "busy" : entry.Status,
                        true,
                        null, null, null,
                        busyOnly ? null : entry.ConnectionId,
                        null,
                        busyOnly ? null : entry.ExternalEventId,
                        busyOnly ? null : entry.Provider,
                        !busyOnly && conn is not null ? ExternalCalendarProviderNames.ToProviderLabel(conn.Provider) : null,
                        busyOnly ? null : entry.OpenInProviderUrl,
                        busyOnly ? null : entry.Location,
                        busyOnly ? null : entry.ParticipantSummaryJson,
                        busyOnly ? null : entry.ProviderModifiedAtUtc,
                        null, null,
                        null, null, null, null, busyOnly ? null : entry.OriginalTimezone)
                    {
                        InternalOriginalTimezone = entry.OriginalTimezone
                    });
                }
            }

            // Temporal list items (due date or reminder falls within the window)
            var windowStartDate = DateOnly.FromDateTime(windowStart);
            var windowEndDate = DateOnly.FromDateTime(windowEnd);
            var windowStartOffset = new DateTimeOffset(windowStart, TimeSpan.Zero);
            var windowEndOffset = new DateTimeOffset(windowEnd, TimeSpan.Zero);

            var temporalListData = (await _lists.ReadAsync(query.FamilyId, cancellationToken))
                .Where(i =>
                    (i.DueDate.HasValue && i.DueDate >= windowStartDate && i.DueDate <= windowEndDate) ||
                    (i.Reminder.HasValue && i.Reminder >= windowStartOffset && i.Reminder <= windowEndOffset) ||
                    (!i.DueDate.HasValue && !i.Reminder.HasValue && i.Repeat != null))
                .ToList();

            foreach (var td in temporalListData)
            {
                DateTime startsAt;
                bool allDay;

                if (td.Reminder.HasValue)
                {
                    startsAt = td.Reminder.Value.UtcDateTime;
                    allDay = false;
                }
                else if (td.DueDate.HasValue)
                {
                    startsAt = td.DueDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                    allDay = true;
                }
                else
                {
                    // Repeat-only item: find the first fire date in the window; skip if pattern doesn't fire.
                    var firstFireDate = RepeatExpansion.GetFireDates(td.Repeat, windowStartDate, windowEndDate).FirstOrDefault();
                    if (firstFireDate == default) continue;
                    startsAt = firstFireDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                    allDay = true;
                }

                var status = td.Checked ? "done" : "pending";
                items.Add(new MemberAgendaItem(
                    "list-item",
                    td.Title,
                    startsAt,
                    null,
                    allDay,
                    status,
                    // list-items are read-only from Agenda — edits go through the Lists surface
                    true,
                    null, null, null, null, null, null, null, null,
                    null, null, null, null,
                    td.ListId, td.ItemId,
                    td.ListName, td.Importance, td.DueDate, td.Reminder));
            }

            var sortedItems = items
                .OrderBy(i => i.StartsAtUtc)
                .ThenBy(i => i.AllDay ? 0 : 1)
                .ToList()
                .AsReadOnly();

            var mode = query.From is not null || query.To is not null ? "range" : "day";

            return new MemberAgendaResponse(
                query.MemberId,
                mode,
                windowStart,
                windowEnd,
                sortedItems);
        }
    }
}
