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
    public sealed record CreateSelfAgendaEvent(string Title, DateOnly Date, TimeOnly Time) : TelegramFamilyIntent("agenda.create");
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

    public Task<IReadOnlyList<CalendarPlanRecord>> OverlapsAsync(AuthorizedTelegramShopping actor,
        TelegramFamilyIntent.CreateSelfAgendaEvent agenda, CancellationToken ct) =>
        plans.GetContainingPlansAsync(actor.Pairing.FamilyId, actor.Binding.PersonId, agenda.Date, agenda.Time, ct);

    public static string FormatClock(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

}
