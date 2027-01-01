using System.Globalization;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Tasks.Contracts;

namespace DomusMind.Application.Abstractions.Calendar;

public sealed record PlanOverlap(Guid Id, string Title, DateTime Start, DateTime End, IReadOnlyList<Guid> ParticipantIds);

public static class FamilyPlanPlanning
{
    public static TimeSpan OfferLifetime => TimeSpan.FromMinutes(10);

    public static async Task<DateOnly?> HouseholdDateAsync(IHouseholdReader household, Guid familyId, DateTime sentAtUtc, CancellationToken ct)
    {
        var zoneId = (await household.GetSettingsAsync(familyId, ct))?.TimeZoneId;
        return zoneId is not null && TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var zone)
            ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(sentAtUtc, zone)) : null;
    }

    public static async Task<(HouseholdMember[] People, string? Error, string? Name)> ResolveParticipantsAsync(
        IHouseholdReader household, Guid familyId, Guid requesterId, string[]? participants, CancellationToken ct)
    {
        var members = await household.GetMembersAsync(familyId, ct) ?? [];
        var requester = members.SingleOrDefault(m => m.Id == requesterId);
        if (requester is null) return ([], "unavailable", null);
        if (participants is null) return ([requester], null, null);
        var people = new List<HouseholdMember>();
        foreach (var name in participants)
        {
            if (string.IsNullOrWhiteSpace(name)) continue;
            var matches = members.Where(m => string.Equals(m.DisplayName, name.Trim(), StringComparison.OrdinalIgnoreCase)
                || string.Equals(m.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length != 1)
                return ([], matches.Length == 0 ? "missing" : "ambiguous", name);
            if (!people.Contains(matches[0])) people.Add(matches[0]);
        }
        if (people.Count == 0) return ([requester], null, null);
        if (requester.Role != "Adult" && (people.Count != 1 || people[0].Id != requester.Id))
            return ([], "restricted", null);
        return (people.ToArray(), null, null);
    }

    public static async Task<PlanOverlap[]> OverlapsAsync(ICalendarPlanReader plans, ITaskReader tasks,
        ICalendarExternalEntryReader calendars, IHouseholdReader household, Guid familyId, HouseholdMember[] people,
        DateOnly date, TimeOnly time, CancellationToken ct)
    {
        var overlaps = new List<PlanOverlap>();
        var ids = people.Select(person => person.Id).ToArray();
        foreach (var id in ids)
        {
            foreach (var plan in await plans.GetContainingPlansAsync(familyId, id, date, time, ct))
                overlaps.Add(new(plan.Id, plan.Title, plan.Date.ToDateTime(plan.Time!.Value),
                    plan.EndDate!.Value.ToDateTime(plan.EndTime!.Value), plan.ParticipantIds));
        }

        foreach (var routine in await tasks.ListRoutineOccurrencesAsync(familyId, date, date, ct))
        {
            if (routine.Time is not { } start || routine.EndTime is not { } end || time < start || time >= end) continue;
            if (routine.Scope == "Household" || routine.Scope == "Members" && routine.TargetMemberIds.Any(ids.Contains))
                overlaps.Add(new(routine.RoutineId, routine.Name, date.ToDateTime(start), date.ToDateTime(end),
                    routine.Scope == "Household" ? [] : routine.TargetMemberIds.ToArray()));
        }

        overlaps.AddRange(await SharedCalendarOverlapsAsync(calendars, household, familyId, ids, date.ToDateTime(time), null, ct));
        return overlaps.DistinctBy(overlap => overlap.Id).ToArray();
    }

    public static async Task<PlanOverlap[]> SharedCalendarOverlapsAsync(ICalendarExternalEntryReader calendars,
        IHouseholdReader household, Guid familyId, Guid[] ids, DateTime instant, DateTime? finish, CancellationToken ct)
    {
        var settings = await household.GetSettingsAsync(familyId, ct);
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(settings?.TimeZoneId ?? "", out var zone)) return [];
        var from = DateOnly.FromDayNumber(Math.Max(0, DateOnly.FromDateTime(instant).DayNumber - 1));
        var to = DateOnly.FromDayNumber(Math.Min(DateOnly.MaxValue.DayNumber, DateOnly.FromDateTime(finish ?? instant).DayNumber + 2));
        var overlaps = new List<PlanOverlap>();
        // The group and the private offer both use shared calendars, with busy time only.
        foreach (var entry in await calendars.GetEntriesAsync(ids, from, to, ct))
        {
            if (!ids.Contains(entry.MemberId) || !entry.IsAllDay && entry.EndsAtUtc is null) continue;
            var times = ExternalEntryTimes.For(entry.StartsAtUtc, entry.EndsAtUtc, entry.IsAllDay, zone.Id);
            var start = times.Date.ToDateTime(times.Time ?? TimeOnly.MinValue);
            var end = times.EndTime is { } time
                ? times.EndDate!.Value.ToDateTime(time)
                : times.LastDay.ToDateTime(TimeOnly.MaxValue);
            if (instant < end && (finish is { } limit ? start < limit : start <= instant))
                overlaps.Add(new(entry.Id, ExternalCalendarEntryRecord.BusyTitle, start, end, [entry.MemberId]));
        }
        return overlaps.ToArray();
    }

    public static Task<ScheduleEventResponse> ScheduleAsync(ICalendarWriter writer, Guid familyId, Guid owner,
        string title, DateOnly date, TimeOnly time, Guid[] ids, CancellationToken ct) =>
        writer.SchedulePlanAsync(title, familyId, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            FormatClock(time), null, null, null, null, ids, null, owner, ct);

    public static string FormatClock(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);
}
