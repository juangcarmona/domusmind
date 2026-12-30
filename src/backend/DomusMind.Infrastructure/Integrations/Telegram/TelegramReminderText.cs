using System.Globalization;
using DomusMind.Modules.Calendar.Contracts;

namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>The words of a reminder in the family group, in the language of the household.</summary>
internal static class TelegramReminderText
{
    internal static string Write(PlanReminderOccurrence reminder, IReadOnlyList<string> people, DateTime now, bool late, string? language)
    {
        var spanish = language is null || language.Split('-', '_')[0].Equals("es", StringComparison.OrdinalIgnoreCase);
        var culture = CultureInfo.GetCultureInfo(spanish ? "es-ES" : "en-GB");
        var day = (reminder.StartsAt.Date - now.Date).Days switch
        {
            0 => spanish ? "hoy" : "today",
            1 => spanish ? "mañana" : "tomorrow",
            _ => reminder.StartsAt.ToString(spanish ? "'el' dddd d 'de' MMMM" : "'on' dddd d MMMM", culture),
        };
        var at = !reminder.HasTime ? "" : spanish
            ? $" a la{(reminder.StartsAt.Hour == 1 ? "" : "s")} {reminder.StartsAt.ToString("H:mm", culture)}"
            : $" at {reminder.StartsAt.ToString("HH:mm", culture)}";
        var title = reminder.Title.ReplaceLineEndings(" ").Trim();
        var who = people.Count == 0 ? "" : $"\n{Join(people, spanish ? "y" : "and")}";
        var note = !late ? "" : spanish ? "\n(Este recordatorio llega tarde.)" : "\n(This reminder is late.)";
        return $"{(spanish ? "Recordatorio" : "Reminder")}: {day}{at}, {title}{who}{note}";
    }

    private static string Join(IReadOnlyList<string> people, string and) =>
        people.Count == 1 ? people[0] : $"{string.Join(", ", people.Take(people.Count - 1))} {and} {people[^1]}";
}
