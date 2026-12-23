using System.Globalization;
using System.Text.RegularExpressions;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramFamilyActionInput(Guid TurnId, Guid HouseholdId, Guid PairingId,
    string Text, string Locale, DateOnly? HouseholdDate, IReadOnlyList<string> AllowedIntents, bool HasCurrentShoppingList = false);

public sealed record TelegramShoppingProduct(string Name, string? Quantity = null, string? Note = null);

public abstract record TelegramFamilyIntent(string Kind)
{
    public sealed record CreateShoppingList(string Name) : TelegramFamilyIntent("shopping.create");
    public sealed record AddShoppingProducts(string? ListName, TelegramShoppingProduct[] Items) : TelegramFamilyIntent("shopping.add");
    public sealed record PurchaseShoppingProducts(string? ListName, string[] Items) : TelegramFamilyIntent("shopping.purchase");
    public sealed record ReadAgenda(DateOnly Date, bool ByMember) : TelegramFamilyIntent("agenda.read");
    public sealed record ResumeShopping(string ListName) : TelegramFamilyIntent("shopping.resume");
    public sealed record ReadPendingShopping(string? ListName) : TelegramFamilyIntent("shopping.pending");
    public sealed record CreateSelfAgendaEvent(string Title, DateOnly Date, TimeOnly Time) : TelegramFamilyIntent("agenda.create");
    public sealed record ClarifyTime(TimeOnly First, TimeOnly Second) : TelegramFamilyIntent("clarify");
    public sealed record Clarify(string Reason) : TelegramFamilyIntent("clarify");
    public sealed record Unsupported() : TelegramFamilyIntent("unsupported");
    public sealed record Unavailable() : TelegramFamilyIntent("unavailable");
}

public interface ITelegramFamilyActionPlanner
{
    Task<TelegramFamilyIntent> PlanAsync(TelegramFamilyActionInput input, CancellationToken ct);
}

public sealed class TelegramFamilyActionPlanning(IDomusMindDbContext db, ITelegramFamilyActionPlanner? planner = null)
{
    public bool Available => planner is not null;
    private static readonly IReadOnlyList<string> WriteIntents = Array.AsReadOnly(new[] { "shopping.create", "shopping.add", "shopping.purchase", "agenda.create" });
    private static readonly IReadOnlyList<string> AgendaIntent = Array.AsReadOnly(new[] { "agenda.create" });

    private static readonly IReadOnlyList<string> ShoppingIntents = Array.AsReadOnly(new[] { "shopping.add", "shopping.purchase" });

    public static bool CanPlan(string text, string username, TelegramQuestion question) =>
        text.StartsWith("@" + username + " ", StringComparison.OrdinalIgnoreCase) && text.Length <= 420
        && !text.Any(c => char.IsControl(c) || c is '\u2028' or '\u2029')
        && (question.IsAction || question.Capability is null);

    public static bool IsShoppingResume(string text, string username) =>
        text.StartsWith("@" + username + " ", StringComparison.OrdinalIgnoreCase)
        && ShoppingResumeName(text[(username.Length + 2)..]) is not null;

    public static string? ShoppingResumeName(string text)
    {
        var match = Regex.Match(text, @"^\s*(?:volvamos|volver|vuelve|regresemos|regresa|retomemos|retoma)\s+a\s+(?:la lista\s+)?(.+?)\s*$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var name = match.Groups[1].Value.Trim().TrimEnd('.', '?', '!').Trim('"', '«', '»').Trim();
        return name.Length is > 0 and <= 200 && !name.Any(char.IsControl) ? name : null;
    }

    public static (string Code, bool Cancel)? Decision(string text, string username)
    {
        var match = Regex.Match(text, @"\A@" + Regex.Escape(username) + @" (confirma|cancela) acci[oó]n ([0-9a-f]{16})\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? (match.Groups[2].Value.ToUpperInvariant(),
            match.Groups[1].Value.Equals("cancela", StringComparison.OrdinalIgnoreCase)) : null;
    }

    public static string? PolicyDecision(string text, string username)
    {
        var match = Regex.Match(text, @"\A@" + Regex.Escape(username) + @" (?:activa|activar) acciones ([0-9a-f]{16})\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? match.Groups[1].Value.ToUpperInvariant() : null;
    }

    public static bool TryClockReply(string text, out TimeOnly clock) =>
        TimeOnly.TryParseExact(text, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out clock);

    public async Task<TelegramFamilyIntent> PlanAsync(AuthorizedTelegramShopping actor, Guid turnId,
        string text, DateTime sentAtUtc, CancellationToken ct, bool continuing = false, bool shoppingOnly = false, bool hasCurrentShoppingList = false)
    {
        var family = FamilyId.From(actor.Pairing.FamilyId);
        var date = await HouseholdDateAsync(family.Value, sentAtUtc, ct);
        var allowed = continuing ? AgendaIntent : shoppingOnly ? ShoppingIntents : WriteIntents;
        var intent = await planner!.PlanAsync(new(turnId, family.Value, actor.Pairing.Id, text, "es", date, allowed, hasCurrentShoppingList), ct);
        intent = BindAgenda(text, date, intent);
        return (intent is TelegramFamilyIntent.Clarify or TelegramFamilyIntent.ClarifyTime or TelegramFamilyIntent.Unsupported or TelegramFamilyIntent.Unavailable
            || allowed.Contains(intent.Kind, StringComparer.Ordinal)) ? intent : new TelegramFamilyIntent.Unavailable();
    }

    public async Task<DateOnly?> HouseholdDateAsync(Guid familyId, DateTime sentAtUtc, CancellationToken ct)
    {
        var family = FamilyId.From(familyId);
        var zoneId = await db.Set<Domain.Family.Family>().AsNoTracking()
            .Where(item => item.Id == family).Select(item => item.TimeZoneId).SingleAsync(ct);
        return zoneId is not null && TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var zone)
            ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(sentAtUtc, zone)) : null;
    }

    public static TelegramFamilyIntent BindAgenda(string text, DateOnly? date, TelegramFamilyIntent intent)
    {
        if (intent is TelegramFamilyIntent.ClarifyTime or TelegramFamilyIntent.Clarify { Reason: "ambiguous_time" })
            return ResolveBareHour(text);
        if (intent is TelegramFamilyIntent.CreateSelfAgendaEvent agenda && !IsGroundedAgendaTime(text, date, agenda))
            return BareHour(text) is null ? new TelegramFamilyIntent.Clarify("ambiguous_request") : ResolveBareHour(text);
        return intent;
    }

    public static string? ReplaceAmbiguousHour(string text, TimeOnly first, TimeOnly second, TimeOnly choice)
    {
        if (choice != first && choice != second) return null;
        if (BareHour(text) is not { } match) return null;
        var hour = int.Parse(match.Value, CultureInfo.InvariantCulture) % 12;
        if (first != new TimeOnly(hour, 0) || second != new TimeOnly(hour + 12, 0)) return null;
        return text[..match.Index].TrimEnd() + " " + FormatClock(choice) + text[(match.Index + match.Length)..];
    }

    private static TelegramFamilyIntent ResolveBareHour(string text)
    {
        if (BareHour(text) is not { } match) return new TelegramFamilyIntent.Clarify("ambiguous_time");
        var hour = int.Parse(match.Value, CultureInfo.InvariantCulture) % 12;
        return new TelegramFamilyIntent.ClarifyTime(new(hour, 0), new(hour + 12, 0));
    }

    private static Group? BareHour(string text)
    {
        if (Regex.IsMatch(text, @"(?<![\d:])\d{1,2}:\d{2}(?![\d:])")) return null;
        var matches = Regex.Matches(text, @"\ba\s+las?\s*(0?[1-9]|1[0-2])(?![\d:])\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (matches.Count != 1) return null;
        var match = matches[0].Groups[1];
        return Regex.IsMatch(text[(match.Index + match.Length)..], @"^\s*(?:[-–]|(?:y|o|a)\s+(?:las?\s*)?\d)", RegexOptions.IgnoreCase)
            ? null : match;
    }

    public static string Explain(TelegramFamilyIntent intent) => intent switch
    {
        TelegramFamilyIntent.Unavailable => "No pude interpretar la petición en este momento. Inténtalo más tarde.",
        TelegramFamilyIntent.Clarify { Reason: "missing_day" } => "¿Para qué día? Indícame una fecha concreta.",
        TelegramFamilyIntent.Clarify { Reason: "missing_subject" } => "¿Es para ti? Repite la petición con «para mí».",
        TelegramFamilyIntent.Clarify { Reason: "ambiguous_time" } => "Repite la petición completa con la hora en formato de 24 horas.",
        TelegramFamilyIntent.Clarify { Reason: "missing_items" } => "¿Qué productos? Indica sus nombres en la petición.",
        TelegramFamilyIntent.Clarify => "Indica una sola acción con su fecha, hora y destinatario cuando corresponda.",
        TelegramFamilyIntent.ClarifyTime choice => $"¿Te refieres a las {FormatClock(choice.First)} o a las {FormatClock(choice.Second)}?",
        _ => "No entendí una acción que pueda realizar. Puedes crear una lista, añadir productos, marcarlos como comprados o añadir un plan para ti.",
    };

    public async Task<bool> OverlapsAsync(AuthorizedTelegramShopping actor, TelegramFamilyIntent.CreateSelfAgendaEvent agenda,
        CancellationToken ct)
    {
        var familyId = FamilyId.From(actor.Pairing.FamilyId);
        var memberId = MemberId.From(actor.Binding.PersonId);
        // A point falls inside a known interval. All-day and point events have no known duration.
        var candidates = await db.Set<CalendarEvent>().AsNoTracking().Where(item => item.FamilyId == familyId
            && item.Status == EventStatus.Scheduled
            && item.Time.Time != null && item.Time.EndTime != null && item.Time.EndDate != null
            && (item.Time.Date < agenda.Date || item.Time.Date == agenda.Date && item.Time.Time <= agenda.Time)
            && (item.Time.EndDate > agenda.Date || item.Time.EndDate == agenda.Date && item.Time.EndTime > agenda.Time)).ToListAsync(ct);
        return candidates.Any(item => item.ParticipantIds.Contains(memberId));
    }

    public static string FormatClock(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    private static bool IsGroundedAgendaTime(string text, DateOnly? anchor, TelegramFamilyIntent.CreateSelfAgendaEvent agenda)
    {
        if (string.IsNullOrWhiteSpace(agenda.Title) || agenda.Title.Trim().Length > 200 || agenda.Title.Any(char.IsControl)
            || !Regex.IsMatch(text, @"\b(?:para\s+m[ií]|tengo|a[nñ][aá]deme)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return false;
        var clocks = Regex.Matches(text, @"(?<![\d:])[0-9]{2}:[0-9]{2}(?![\d:])")
            .Select(match => match.Value).Distinct(StringComparer.Ordinal).ToArray();
        if (clocks.Length != 1 || clocks[0] != FormatClock(agenda.Time)) return false;
        var days = Regex.Matches(text, @"\b(?:\d{4}-\d{2}-\d{2}|hoy|manana|mañana|ayer)\b", RegexOptions.IgnoreCase)
            .Select(match => match.Value.ToLowerInvariant()).Distinct(StringComparer.Ordinal).ToArray();
        if (days.Length != 1) return false;
        return days[0] switch
        {
            "hoy" => anchor == agenda.Date,
            "ayer" => anchor > DateOnly.MinValue && anchor.Value.AddDays(-1) == agenda.Date,
            "manana" or "mañana" => anchor < DateOnly.MaxValue && anchor.Value.AddDays(1) == agenda.Date,
            _ => DateOnly.TryParseExact(days[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
                && day == agenda.Date,
        };
    }
}
