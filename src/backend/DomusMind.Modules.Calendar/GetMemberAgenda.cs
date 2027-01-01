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
        Guid RequestedByUserId,
        bool IncludeGoogleCalendarEntries = true)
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

            // The Plans of the person, and the ones for nobody in particular (BR-AGENDA-MEMBER-SCOPE-PLANS).
            // ParticipantIds is stored as JSON, so we load all family events and filter in memory.
            var familyEvents = await _dbContext
                .Set<CalendarEvent>()
                .AsNoTracking()
                .Where(e => e.FamilyId == FamilyId.From(query.FamilyId) &&
                            e.Status != EventStatus.Cancelled)
                .ToListAsync(cancellationToken);

            var events = familyEvents.Where(e => e.ParticipantIds.Count == 0 || e.ParticipantIds.Contains(memberId)).ToList();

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
            var feedsByConnection = await _dbContext
                .Set<ExternalCalendarConnection>()
                .AsNoTracking()
                .Include(c => c.Feeds)
                .Where(c => c.MemberId == memberId && c.Status != ExternalCalendarConnectionStatus.Disconnected &&
                    (query.IncludeGoogleCalendarEntries || c.Provider != ExternalCalendarProvider.Google))
                .ToListAsync(cancellationToken);

            if (feedsByConnection.Count > 0)
            {
                var viewer = feedsByConnection.Any(c => c.Provider == ExternalCalendarProvider.Google)
                    ? await _household.FindMemberByAccountAsync(query.FamilyId, query.RequestedByUserId, cancellationToken)
                    : null;
                bool CanRead(ExternalCalendarConnection connection, ExternalCalendarFeed feed) =>
                    ExternalCalendarDisclosure.IsShared(connection, feed) || viewer?.Id == connection.MemberId.Value;

                var selectedFeedIds = feedsByConnection
                    .SelectMany(c => c.Feeds.Where(f => f.IsSelected && CanRead(c, f)).Select(f => f.Id))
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

            // An item appears on every day that its due date, its reminder or its repeat gives inside the window.
            var windowStartDate = DateOnly.FromDateTime(windowStart);
            var windowEndDate = DateOnly.FromDateTime(windowEnd);
            var windowStartOffset = new DateTimeOffset(windowStart, TimeSpan.Zero);
            var windowEndOffset = new DateTimeOffset(windowEnd, TimeSpan.Zero);

            var requester = await _household.FindMemberByAccountAsync(query.FamilyId, query.RequestedByUserId, cancellationToken);
            var ownAgenda = requester?.Id == query.MemberId && requester.Role != "Pet";
            var childAgenda = !ownAgenda && requester is { IsManager: true } &&
                await _household.FindMemberAsync(query.FamilyId, query.MemberId, cancellationToken) is { Role: "Child" };
            foreach (var td in await _lists.ReadAsync(query.FamilyId, cancellationToken,
                ownAgenda || childAgenda ? query.MemberId : null, childAgenda))
            {
                DateTime? reminder = td.Reminder >= windowStartOffset && td.Reminder <= windowEndOffset ? td.Reminder.Value.UtcDateTime : null;
                DateOnly? reminderDay = reminder.HasValue ? DateOnly.FromDateTime(reminder.Value) : null;
                var moments = RepeatExpansion
                    .GetUntimedDays(td.DueDate, reminderDay, td.Repeat, td.RepeatStartsOn, windowStartDate, windowEndDate)
                    .Select(day => (StartsAt: day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), AllDay: true))
                    .Concat(reminder.HasValue ? [(StartsAt: reminder.Value, AllDay: false)] : []);

                items.AddRange(moments.Select(moment => new MemberAgendaItem(
                    "list-item",
                    td.Title,
                    moment.StartsAt,
                    null,
                    moment.AllDay,
                    td.Checked ? "done" : "pending",
                    // list-items are read-only from Agenda — edits go through the Lists surface
                    true,
                    null, null, null, null, null, null, null, null,
                    null, null, null, null,
                    td.ListId, td.ItemId,
                    td.ListName, td.Importance, td.DueDate, td.Reminder)));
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
