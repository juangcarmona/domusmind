using System.Globalization;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.EntityFrameworkCore;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Temporal;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Tasks.Contracts;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Reads one household Agenda day for the linked adult behind the live web chat request.</summary>
internal static class ReadAgentAgenda
{
    internal sealed record Query(AgentPrincipal Agent, string Day, bool Mine = false) : IQuery<AgendaReadToolResponse?>;

    private const int Limit = 150;

    internal sealed class Handler(IUserFamilyAccessReader households, IHouseholdReader members,
        ICalendarPlanReader plans, ITaskReader tasks, ISharedTemporalListReader lists,
        IMealPlanAgendaReader meals, ICalendarExternalEntryReader calendars, TimeProvider clock, PlatformDbContext db,
        WorkQueue queue, ITemporalListReader personalLists) : IQueryHandler<Query, AgendaReadToolResponse?>
    {
        public async Task<AgendaReadToolResponse?> Handle(Query query, CancellationToken ct)
        {
            var account = query.Agent.MemberId;
            if (await households.GetFamilyIdForUserAsync(account, ct) is not { } family
                || await members.FindMemberByAccountAsync(family, account, ct) is not { Role: "Adult" } requester)
                return null;

            var settings = await members.GetSettingsAsync(family, ct);
            if (ResolveDay(query.Day, settings?.TimeZoneId, clock.GetUtcNow()) is not { } day)
                return new(null, [], false);

            var roster = (await members.GetMembersAsync(family, ct) ?? []).ToDictionary(member => member.Id, member => member.DisplayName);
            string[] Names(IEnumerable<Guid> ids) => ids.Distinct().Where(roster.ContainsKey).Select(id => roster[id]).ToArray();
            string[] Assigned(Guid? id) => id is { } member ? Names([member]) : [];

            var planRows = (await plans.GetScheduledAsync(family, null, day, day, Limit + 1, ct))
                .Select(plan => new AgendaPlanToolItem(plan.Id, plan.Title, plan.Date, plan.Time, plan.EndDate, plan.EndTime)
                {
                    People = Names(plan.ParticipantIds),
                }).ToArray();

            var due = await tasks.ListAsync(family, new TaskListFilter(PendingOnly: true, DueFrom: day, DueTo: day), ct);
            var entries = due.Select(task => new AgendaEntryToolItem("task", task.Title, task.DueTime, null, Assigned(task.AssigneeId))).ToList();
            foreach (var routine in await tasks.ListRoutineOccurrencesAsync(family, day, day, ct))
            {
                var people = Names(routine.TargetMemberIds);
                if (routine.Scope == "Household" || routine.Scope == "Members" && people.Length > 0)
                    entries.Add(new AgendaEntryToolItem("routine", routine.Name, routine.Time, routine.EndTime,
                        routine.Scope == "Members" ? people : []));
            }

            var temporalItems = query.Mine
                ? await personalLists.ReadAsync(family, ct, requester.Id)
                : await lists.ReadSharedAsync(family, ct);
            var dueItems = temporalItems.Where(item => !item.Checked &&
                (item.DueDate == day || OnDay(item.Reminder, day) || RepeatExpansion.FiresOn(item.Repeat, item.RepeatStartsOn, day))).ToArray();
            if (!await queue.TrackListsAsync(query.Agent.ItemId, query.Agent.Generation, dueItems.Select(i => i.ListId).Distinct().ToArray(), ct))
                return null;
            foreach (var item in dueItems)
                entries.Add(new AgendaEntryToolItem("list", item.Title, OnDay(item.Reminder, day) ? TimeOnly.FromDateTime(item.Reminder!.Value.UtcDateTime) : null,
                    null, Assigned(item.TargetMemberId)));

            var notes = await plans.GetNotesAsync(family, day, Limit + 1, ct);
            entries.AddRange(notes.Select(note => new AgendaEntryToolItem("note", note.Text, null, null, [])));

            var offsetFromMonday = ((int)day.DayOfWeek + 6) % 7;
            var week = await meals.ReadAsync(family, day.AddDays(-Math.Min(offsetFromMonday, day.DayNumber)), ct);
            entries.AddRange(week.Slots.Where(slot => slot.DayOfWeek == day.DayOfWeek.ToString())
                .Select(slot => new AgendaEntryToolItem(slot.MealType, slot.Label ?? slot.Notes ?? "", null, null, [])));

            var includeGoogle = await db.WorkItems.AsNoTracking().AnyAsync(
                item => item.Id == new WorkItemId(query.Agent.RootId) && item.Routing == WorkRoutings.LocalOnly, ct);

            // Reuse Calendar's disclosure port, as Telegram does; provider privacy and feed selection stay there.
            Guid? privateOwner = query.Mine ? requester.Id : null;
            var stopped = await calendars.GetMembersWithStoppedCalendarsAsync(roster.Keys.ToArray(), ct,
                includeGoogleCalendarEntries: includeGoogle, privateOwner: privateOwner);
            var calendarRows = await calendars.GetEntriesAsync(roster.Keys.ToArray(),
                DateOnly.FromDayNumber(Math.Max(0, day.DayNumber - 1)),
                DateOnly.FromDayNumber(Math.Min(DateOnly.MaxValue.DayNumber, day.DayNumber + 2)), ct,
                privateOwner: privateOwner, includeGoogleCalendarEntries: includeGoogle);
            var zoneAvailable = TimeZoneInfo.TryFindSystemTimeZoneById(settings?.TimeZoneId ?? "", out var zone);
            foreach (var entry in calendarRows)
            {
                // Timed entries cannot be assigned a civil day without the household time zone.
                if (!entry.IsAllDay && !zoneAvailable) continue;
                DateTime Local(DateTime utc) => entry.IsAllDay ? utc :
                    TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone!);
                var start = Local(entry.StartsAtUtc);
                var end = entry.EndsAtUtc is { } until ? Local(until) : start;
                var lastDay = end > start ? DateOnly.FromDateTime(end.AddTicks(-1)) : DateOnly.FromDateTime(start);
                if (DateOnly.FromDateTime(start) > day || lastDay < day) continue;
                entries.Add(new AgendaEntryToolItem("external-calendar-entry",
                    query.Mine && entry.MemberId == requester.Id ? entry.Title : ExternalCalendarEntryRecord.BusyTitle,
                    entry.IsAllDay ? null : TimeOnly.FromDateTime(start),
                    entry.IsAllDay ? null : TimeOnly.FromDateTime(end), Names([entry.MemberId])));
            }

            if (await households.GetFamilyIdForUserAsync(account, ct) != family
                || await members.FindMemberByAccountAsync(family, account, ct) is not { Role: "Adult" })
                return null;

            return new AgendaReadToolResponse(day, planRows.Take(Limit).ToArray(), planRows.Length + entries.Count > Limit)
            {
                GoogleCalendarsExcluded = !includeGoogle,
                CalendarsNotUpdated = stopped.Concat(zoneAvailable ? [] : calendarRows.Where(x => !x.IsAllDay).Select(x => x.MemberId))
                    .Distinct().Where(roster.ContainsKey).Select(id => roster[id]).Order(StringComparer.Ordinal).ToArray(),
                Entries = entries.OrderBy(item => item.Time is null).ThenBy(item => item.Time)
                    .ThenBy(item => item.Title, StringComparer.OrdinalIgnoreCase).Take(Math.Max(0, Limit - planRows.Length)).ToArray(),
            };
        }

        private static bool OnDay(DateTimeOffset? reminder, DateOnly day) =>
            reminder is { } instant && DateOnly.FromDateTime(instant.UtcDateTime) == day;
    }

    private static DateOnly? ResolveDay(string value, string? zoneId, DateTimeOffset now)
    {
        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return date;
        if (value is not ("today" or "tomorrow") || string.IsNullOrEmpty(zoneId)
            || !TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var zone))
            return null;

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        return value == "today" ? today : today.AddDays(1);
    }
}
