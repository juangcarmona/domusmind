using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DomusMind.Application.Features.Chats.Telegram;

public static class TelegramFamilyIntentParser
{
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        PropertyNameCaseInsensitive = false,
        AllowDuplicateProperties = false,
    };

    public static TelegramFamilyIntent? ReadProposal(string kind, JsonElement arguments, bool hasCurrentShoppingList, bool owl = false)
    {
        if (arguments.ValueKind != JsonValueKind.Object) return null;
        if (kind == "shopping.create" && arguments.Deserialize<ShoppingArguments>(Wire) is { } shopping
            && (owl ? OwlListName(shopping.Name) : BoundedText(shopping.Name, 400)))
            return new TelegramFamilyIntent.CreateShoppingList(shopping.Name);
        if (kind == "shopping.add" && arguments.Deserialize<AddArguments>(Wire) is { } add
            && (add.ListName is null || (owl ? OwlListName(add.ListName) : Text(add.ListName, 160))) && (add.ListName != null || hasCurrentShoppingList) && add.Items is { Length: >= 1 and <= 5 }
            && add.Items.All(item => item is not null && Text(item.Name, 160)
                && OptionalText(item.Quantity, 64) && OptionalText(item.Note, 160))
            && DistinctNames(add.Items.Select(item => item.Name)))
            return new TelegramFamilyIntent.AddShoppingProducts(add.ListName, add.Items);
        if (kind == "shopping.purchase" && arguments.Deserialize<PurchaseArguments>(Wire) is { } purchase
            && (purchase.ListName is null || (owl ? OwlListName(purchase.ListName) : Text(purchase.ListName, 160))) && (purchase.ListName != null || hasCurrentShoppingList)
            && purchase.Purchased && purchase.Items is { Length: >= 1 and <= 5 }
            && purchase.Items.All(item => item is not null && Text(item.Name, 160))
            && DistinctNames(purchase.Items.Select(item => item.Name)))
            return new TelegramFamilyIntent.PurchaseShoppingProducts(purchase.ListName, purchase.Items.Select(item => item.Name).ToArray());
        if (kind == "agenda.create" && arguments.Deserialize<AgendaArguments>(Wire) is { } agenda
            && BoundedText(agenda.Title, 800) && agenda.Date != default && Clock(agenda.Time, out var clock))
            return new TelegramFamilyIntent.CreateSelfAgendaEvent(agenda.Title, agenda.Date, clock);
        if (kind == "agenda.read" && arguments.Deserialize<AgendaReadArguments>(Wire) is { Scope: "household" } agendaDay
            && agendaDay.Date != default)
            return new TelegramFamilyIntent.ReadAgenda(agendaDay.Date, agendaDay.ByMember);
        if (kind == "shopping.pending" && arguments.Deserialize<PendingArguments>(Wire) is { } pending
            && (pending.ListName is null || OwlListName(pending.ListName)))
            return new TelegramFamilyIntent.ReadPendingShopping(pending.ListName);
        return null;
    }

    private static bool OwlListName(string? value) => value is { Length: <= 200 } && Text(value, 800);

    private static bool DistinctNames(IEnumerable<string> names) =>
        names.Select(name => name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == names.Count();
    private static bool Text(string? value, int bytes) => value is not null && BoundedText(value, bytes) && !value.Any(c => c is '\u2028' or '\u2029');
    private static bool OptionalText(string? value, int characters) => value is null || Text(value, characters);

    public static bool Clock(string? value, out TimeOnly time) =>
        TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    public static bool BoundedText(string? value, int bytes) => !string.IsNullOrWhiteSpace(value)
        && Encoding.UTF8.GetByteCount(value) <= bytes && !value.Any(char.IsControl);

    private sealed record AgendaReadArguments(DateOnly Date, string Scope, bool ByMember);
    private sealed record PendingArguments(string? ListName);
    private sealed record AgendaArguments(string Title, DateOnly Date, string Time);
    private sealed record ShoppingArguments(string Name);
    private sealed record AddArguments(string? ListName, TelegramShoppingProduct[] Items);
    private sealed record ProductReference(string Name);
    private sealed record PurchaseArguments(string? ListName, ProductReference[] Items, bool Purchased);
}
