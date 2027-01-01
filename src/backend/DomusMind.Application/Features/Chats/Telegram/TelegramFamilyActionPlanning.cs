using DomusMind.Modules.Platform.Contracts;
using System.Globalization;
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

public sealed class TelegramFamilyActionPlanning(IHouseholdReader household, ICalendarPlanReader plans)
{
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

    public async Task<(HouseholdMember[] People, string? Question)> ResolveAsync(AuthorizedTelegramShopping actor,
        TelegramFamilyIntent.CreateSelfAgendaEvent agenda, CancellationToken ct)
    {
        var members = await household.GetMembersAsync(actor.Pairing.FamilyId, ct) ?? [];
        var requester = members.SingleOrDefault(m => m.Id == actor.Binding.PersonId);
        if (requester is null) return ([], "No puedo verificar tu acceso a la Agenda.");
        if (agenda.Participants is null) return ([requester], null);
        var people = new List<HouseholdMember>();
        foreach (var name in agenda.Participants)
        {
            var matches = members.Where(m => string.Equals(m.DisplayName, name.Trim(), StringComparison.OrdinalIgnoreCase)
                || string.Equals(m.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length != 1)
                return ([], matches.Length == 0 ? $"No encuentro a «{name}». ¿Quién participa?"
                    : $"Hay varias personas llamadas «{name}». ¿A quién te refieres?");
            if (!people.Contains(matches[0])) people.Add(matches[0]);
        }
        if (requester.Role != "Adult" && (people.Count != 1 || people[0].Id != requester.Id))
            return ([], "Solo puedes crear planes para ti. Una persona adulta puede hacerlo para los demás.");
        return (people.ToArray(), null);
    }

    public async Task<CalendarPlanRecord[]> OverlapsAsync(Guid familyId, HouseholdMember[] people,
        TelegramFamilyIntent.CreateSelfAgendaEvent agenda, CancellationToken ct)
    {
        var overlaps = new List<CalendarPlanRecord>();
        foreach (var person in people)
            overlaps.AddRange(await plans.GetContainingPlansAsync(familyId, person.Id, agenda.Date, agenda.Time, ct));
        return overlaps.DistinctBy(plan => plan.Id).ToArray();
    }

    public static string FormatClock(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

}
