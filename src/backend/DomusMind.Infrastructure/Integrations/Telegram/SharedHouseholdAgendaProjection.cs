using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

// The household Agenda includes routines for current members and the household meal plan.
// Outlook and Google imports follow the same conversational disclosure rule.
internal static class SharedHouseholdAgendaProjection
{
    internal static async Task<bool> AddDayAsync(IHouseholdReader household, ICalendarPlanReader plans, ITaskReader taskReader,
        IMealPlanAgendaReader mealPlans, FamilyId family, DateOnly day,
        ICollection<TelegramReadRow> rows, int limit, CancellationToken ct)
    {
        var routinesTruncated = await AddRoutinesAsync(household, taskReader, family, day, rows, limit, ct);

        var notes = (await plans.GetNotesAsync(family.Value, day, limit + 1, ct))
            .Select(note => new TelegramReadRow(note.Id, "Nota de Agenda", note.Text, day,
                null, null, null, null, null, null, null, null, null)).ToList();
        foreach (var note in notes) rows.Add(note);

        var firstDaySetting = (await household.GetSettingsAsync(family.Value, ct))?.FirstDayOfWeek;
        var firstDay = Enum.TryParse<DayOfWeek>(firstDaySetting, ignoreCase: true, out var configured) && Enum.IsDefined(configured)
            ? configured : DayOfWeek.Monday;
        var daysSinceStart = (7 + (int)day.DayOfWeek - (int)firstDay) % 7;
        var weekStart = day.AddDays(-Math.Min(daysSinceStart, day.DayNumber));
        var meals = await mealPlans.ReadAsync(family.Value, weekStart, ct);
        foreach (var slot in meals.Slots.Where(item => item.DayOfWeek == day.DayOfWeek.ToString()))
        {
            var mealType = slot.MealType switch
            {
                "Breakfast" => "Desayuno",
                "MidMorningSnack" => "Media mañana",
                "Lunch" => "Almuerzo",
                "AfternoonSnack" => "Merienda",
                "Dinner" => "Cena",
                _ => "Comida",
            };
            var title = slot.MealSourceType switch
            {
                "Leftovers" => "Sobras",
                "External" => "Fuera de casa",
                _ => slot.Label ?? slot.Notes,
            };
            if (!string.IsNullOrWhiteSpace(title))
                rows.Add(new(family.Value, "Plan de comidas", $"{mealType} · {title}", day));
        }
        return routinesTruncated || notes.Count > limit;
    }

    /// <summary>Adds the connected calendars and returns who has one that has stopped updating.</summary>
    internal static async Task<IReadOnlyList<string>> AddCalendarsAsync(IHouseholdReader household, ICalendarExternalEntryReader calendars,
        AuthorizedTelegramRead access, TelegramQuestion question, List<TelegramReadRow> rows, CancellationToken ct)
    {
        if (question.PersonalCalendars == TelegramPersonalCalendars.None) return [];

        var details = question.PersonalCalendars == TelegramPersonalCalendars.Requester;
        var members = await household.GetMembersAsync(access.Pairing.FamilyId, ct) ?? [];
        if (details)
        {
            var requester = access.RequesterUserId is { } account
                ? await household.FindMemberByAccountAsync(access.Pairing.FamilyId, account, ct) : null;
            members = members.Where(member => member.Id == requester?.Id).ToArray();
        }

        // Verified group IDs are negative. Only a one-to-one destination can use the owner's private scope.
        var privateOwner = details && access.Pairing.ChatId > 0 && access.Pairing.State == "Verified"
            ? members.SingleOrDefault()?.Id : null;
        var names = members.ToDictionary(member => member.Id, member => member.DisplayName);
        // One more day on each side, because an instant can fall on another local day.
        var entries = await calendars.GetEntriesAsync(names.Keys, question.From.AddDays(-1), question.To.AddDays(2), ct,
            privateOwner: privateOwner);
        rows.AddRange(entries.Select(entry => CalendarRow(entry, names[entry.MemberId], details, access.Scope.TimeZone))
            .Where(row => row.Date <= question.To && (row.EndDate ?? row.Date) >= question.From));

        var stopped = await calendars.GetMembersWithStoppedCalendarsAsync(names.Keys, ct, privateOwner: privateOwner);
        return stopped.Select(id => names[id]).Order(StringComparer.Ordinal).ToArray();
    }

    internal static TelegramReadRow CalendarRow(ExternalCalendarEntryRecord entry, string owner, bool details, TimeZoneInfo zone)
    {
        var title = details && entry.Title != ExternalCalendarEntryRecord.BusyTitle ? entry.Title : "Ocupado";
        if (entry.IsAllDay)
        {
            var first = DateOnly.FromDateTime(entry.StartsAtUtc);
            // The end of an all-day entry is the midnight after its last day.
            var last = entry.EndsAtUtc is { } until ? DateOnly.FromDateTime(until.AddTicks(-1)) : first;
            return new(entry.Id, TelegramReadRow.CalendarKind, title, first, EndDate: last > first ? last : null, PersonName: owner);
        }

        var start = Local(entry.StartsAtUtc);
        var end = entry.EndsAtUtc is { } ends ? Local(ends) : (DateTime?)null;
        // An entry that ends at midnight does not take part of the next day.
        if (end is { } midnight && midnight > start && midnight.TimeOfDay == TimeSpan.Zero) end = midnight.AddMinutes(-1);
        return new(entry.Id, TelegramReadRow.CalendarKind, title, DateOnly.FromDateTime(start), TimeOnly.FromDateTime(start),
            end is { } day && day.Date > start.Date ? DateOnly.FromDateTime(day) : null,
            end is { } time ? TimeOnly.FromDateTime(time) : null, PersonName: owner);

        DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);
    }

    internal static string Coverage(TelegramPersonalCalendars calendars, IReadOnlyList<string> outdated) =>
        "Agenda compartida del hogar. " + calendars switch
        {
            TelegramPersonalCalendars.BusyTime => "Los calendarios personales aparecen sólo como tiempo ocupado.",
            TelegramPersonalCalendars.Requester => "Incluye los calendarios conectados de quien pregunta, no los de los demás.",
            _ => "Los calendarios personales quedan fuera de este alcance.",
        } + (outdated.Count == 0 ? "" : $" Hay calendarios sin actualizar: {string.Join(", ", outdated)}.");

    private static async Task<bool> AddRoutinesAsync(IHouseholdReader household, ITaskReader taskReader, FamilyId family, DateOnly day,
        ICollection<TelegramReadRow> rows, int limit, CancellationToken ct)
    {
        var routines = await taskReader.ListRoutineOccurrencesAsync(family.Value, day, day, ct);
        var due = routines.Take(limit + 1).ToArray();
        var targets = due.Where(item => item.Scope == "Members")
            .SelectMany(item => item.TargetMemberIds).Distinct().Select(MemberId.From).ToArray();
        var names = targets.Length == 0 ? new Dictionary<MemberId, string>() :
            (await household.GetMembersAsync(family.Value, ct) ?? [])
                .Where(member => targets.Contains(MemberId.From(member.Id)))
                .ToDictionary(member => MemberId.From(member.Id), member => member.DisplayName);

        foreach (var routine in due)
        {
            string? people = null;
            if (routine.Scope == "Members")
            {
                var currentNames = routine.TargetMemberIds.Select(MemberId.From).Where(names.ContainsKey).Select(id => names[id])
                    .OrderBy(name => name, StringComparer.Ordinal).ToArray();
                if (currentNames.Length == 0)
                    continue;
                people = string.Join(", ", currentNames);
            }

            rows.Add(new(routine.RoutineId, "Rutina", routine.Name, day, routine.Time,
                EndTime: routine.EndTime, PersonName: people));
        }

        return routines.Count > limit;
    }
}
