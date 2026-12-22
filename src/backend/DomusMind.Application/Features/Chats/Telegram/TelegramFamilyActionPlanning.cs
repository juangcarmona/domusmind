using System.Globalization;
using System.Text.RegularExpressions;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramFamilyActionInput(Guid TurnId, string Text, string Locale, DateOnly? HouseholdDate);

public abstract record TelegramFamilyIntent(string Kind)
{
    public sealed record CreateShoppingList(string Name) : TelegramFamilyIntent("shopping.create");
    public sealed record CreateSelfAgendaEvent(string Title, DateOnly Date, TimeOnly Time) : TelegramFamilyIntent("agenda.create");
    public sealed record ClarifyTime(TimeOnly First, TimeOnly Second) : TelegramFamilyIntent("clarify");
    public sealed record Unsupported() : TelegramFamilyIntent("unsupported");
}

public interface ITelegramFamilyActionPlanner
{
    Task<TelegramFamilyIntent> PlanAsync(TelegramFamilyActionInput input, CancellationToken ct);
}

public sealed class TelegramFamilyActionPlanning(IDomusMindDbContext db, ITelegramFamilyActionPlanner? planner = null)
{
    public bool Available => planner is not null;

    public static bool CanPlan(string text, string username, TelegramQuestion question) =>
        text.StartsWith("@" + username + " ", StringComparison.OrdinalIgnoreCase) && text.Length <= 420
        && !text.Any(c => char.IsControl(c) || c is '\u2028' or '\u2029')
        && (question.IsAction || question.Capability is null);

    public static (string Code, bool Cancel)? Decision(string text, string username)
    {
        var match = Regex.Match(text, @"\A@" + Regex.Escape(username) + @" (confirma|cancela) acci[oó]n ([0-9a-f]{16})\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? (match.Groups[2].Value.ToUpperInvariant(),
            match.Groups[1].Value.Equals("cancela", StringComparison.OrdinalIgnoreCase)) : null;
    }

    public async Task<TelegramFamilyIntent> PlanAsync(AuthorizedTelegramShopping actor, Guid turnId,
        string original, DateTime sentAtUtc, CancellationToken ct)
    {
        var text = original[(actor.Pairing.BotUsername.Length + 2)..].Trim();
        var family = FamilyId.From(actor.Pairing.FamilyId);
        var zoneId = await db.Set<Domain.Family.Family>().AsNoTracking()
            .Where(item => item.Id == family).Select(item => item.TimeZoneId).SingleAsync(ct);
        DateOnly? date = null;
        if (zoneId is not null && TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var zone))
            date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(sentAtUtc, zone));
        return await planner!.PlanAsync(new(turnId, text, "es", date), ct);
    }

    public async Task<string> ExplainNonExecutableAsync(AuthorizedTelegramShopping actor, TelegramFamilyIntent intent,
        CancellationToken ct)
    {
        if (intent is TelegramFamilyIntent.ClarifyTime choice && choice.First != choice.Second)
            return FormattableString.Invariant(
                $"¿Te refieres a las {choice.First:HH:mm} o a las {choice.Second:HH:mm}? Repite la petición con la hora completa.");
        if (intent is not TelegramFamilyIntent.CreateSelfAgendaEvent agenda)
            return "No entendí una acción que pueda realizar. Puedes pedir una lista de compra con nombre.";

        var familyId = FamilyId.From(actor.Pairing.FamilyId);
        var memberId = MemberId.From(actor.Binding.PersonId);
        // A point falls inside a known interval. All-day and point events have no known duration.
        var candidates = await db.Set<CalendarEvent>().AsNoTracking().Where(item => item.FamilyId == familyId
            && item.Status == EventStatus.Scheduled
            && item.Time.Time != null && item.Time.EndTime != null && item.Time.EndDate != null
            && (item.Time.Date < agenda.Date || item.Time.Date == agenda.Date && item.Time.Time <= agenda.Time)
            && (item.Time.EndDate > agenda.Date || item.Time.EndDate == agenda.Date && item.Time.EndTime > agenda.Time)).ToListAsync(ct);
        var overlap = candidates.Any(item => item.ParticipantIds.Contains(memberId));
        var day = agenda.Date.ToString("d 'de' MMMM", CultureInfo.GetCultureInfo("es-ES"));
        var when = FormattableString.Invariant($"el {day} a las {agenda.Time:HH:mm}");
        return overlap ? $"Ya tienes un plan con horario {when}. No he creado otro."
            : $"Entendí que quieres añadir un plan {when}. Crear planes desde aquí aún no está disponible.";
    }
}
