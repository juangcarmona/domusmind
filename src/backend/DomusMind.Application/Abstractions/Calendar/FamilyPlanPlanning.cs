using System.Globalization;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Application.Abstractions.Calendar;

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

    public static async Task<CalendarPlanRecord[]> OverlapsAsync(ICalendarPlanReader plans, Guid familyId, HouseholdMember[] people,
        DateOnly date, TimeOnly time, CancellationToken ct)
    {
        var overlaps = new List<CalendarPlanRecord>();
        foreach (var person in people)
            overlaps.AddRange(await plans.GetContainingPlansAsync(familyId, person.Id, date, time, ct));
        return overlaps.DistinctBy(plan => plan.Id).ToArray();
    }

    public static Task<ScheduleEventResponse> ScheduleAsync(ICalendarWriter writer, Guid familyId, Guid owner,
        string title, DateOnly date, TimeOnly time, Guid[] ids, CancellationToken ct) =>
        writer.SchedulePlanAsync(title, familyId, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            FormatClock(time), null, null, null, null, ids, null, owner, ct);

    public static string FormatClock(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);
}
