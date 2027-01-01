using DomusMind.Modules.Platform.Contracts;
using System.Globalization;
using static DomusMind.Application.Features.Chats.Telegram.TelegramFamilyIntent;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Calendar.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramShoppingProduct(string Name, string? Quantity = null, string? Note = null);

public abstract record TelegramFamilyIntent(string Kind)
{
    public IReadOnlyList<RememberedFactVersion>? FactEvidence { get; init; }

    public sealed record CreateShoppingList(string Name) : TelegramFamilyIntent("shopping.create");
    public sealed record AddShoppingProducts(string? ListName, TelegramShoppingProduct[] Items) : TelegramFamilyIntent("shopping.add");
    public sealed record PurchaseShoppingProducts(string? ListName, string[] Items, string Change = "mark") : TelegramFamilyIntent("shopping.purchase");
    public sealed record CreateSelfAgendaEvent(string Title, DateOnly Date, TimeOnly Time, string[]? Participants = null) : TelegramFamilyIntent("agenda.create");
}

public interface IChatPlanNotices
{
    Task<Guid?> GroupAsync(Guid family, CancellationToken ct);
    Task QueueAsync(Guid family, Guid group, Guid plan, CancellationToken ct);
}

public sealed class TelegramFamilyActionPlanning(IHouseholdReader household, ICalendarPlanReader plans)
{
    public static TimeSpan OfferLifetime => TimeSpan.FromMinutes(10);

    public bool Available => true;

    public static bool TryClockReply(string text, out TimeOnly clock) =>
        TimeOnly.TryParseExact(text, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out clock);

    public async Task<DateOnly?> HouseholdDateAsync(Guid familyId, DateTime sentAtUtc, CancellationToken ct)
    {
        var family = FamilyId.From(familyId);
        var zoneId = (await household.GetSettingsAsync(family.Value, ct))?.TimeZoneId;
        return zoneId is not null && TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var zone)
            ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(sentAtUtc, zone)) : null;
    }

    public Task<IReadOnlyList<CalendarPlanRecord>> OverlapsAsync(Guid familyId, Guid memberId,
        TelegramFamilyIntent.CreateSelfAgendaEvent agenda, CancellationToken ct) =>
        plans.GetContainingPlansAsync(familyId, memberId, agenda.Date, agenda.Time, ct);

    public async Task<(HouseholdMember[] People, string? Error, string? Name)> ResolveParticipantsAsync(Guid familyId, Guid requesterId,
        CreateSelfAgendaEvent agenda, CancellationToken ct)
    {
        var members = await household.GetMembersAsync(familyId, ct) ?? [];
        var requester = members.SingleOrDefault(m => m.Id == requesterId);
        if (requester is null) return ([], "unavailable", null);
        if (agenda.Participants is null) return ([requester], null, null);
        var people = new List<HouseholdMember>();
        foreach (var name in agenda.Participants)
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

    public async Task<CalendarPlanRecord[]> OverlapsAsync(Guid familyId, HouseholdMember[] people,
        CreateSelfAgendaEvent agenda, CancellationToken ct)
    {
        var overlaps = new List<CalendarPlanRecord>();
        foreach (var person in people)
            overlaps.AddRange(await OverlapsAsync(familyId, person.Id, agenda, ct));
        return overlaps.DistinctBy(plan => plan.Id).ToArray();
    }

    public static Task<ScheduleEventResponse> ScheduleAsync(ICalendarWriter writer, Guid familyId, Guid owner,
        CreateSelfAgendaEvent agenda, Guid[] ids, CancellationToken ct) =>
        writer.SchedulePlanAsync(agenda.Title, familyId, agenda.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            FormatClock(agenda.Time), null, null, null, null, ids, null, owner, ct);

    public static string FormatClock(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

}
