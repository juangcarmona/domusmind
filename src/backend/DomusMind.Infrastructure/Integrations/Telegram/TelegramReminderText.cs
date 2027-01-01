using System.Globalization;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>The words of a reminder in the family group, in the language of the household.</summary>
internal static class TelegramReminderText
{
    internal static string PlanNotice(string title, string[] people, DateOnly day, TimeOnly time, HouseholdSettings settings)
    {
        var label = settings.PrimaryLanguageCode?.Split('-', '_')[0].ToLowerInvariant() switch
        {
            "es" => "Agenda de",
            "de" => "Termin für",
            "fr" => "Agenda de",
            "it" => "Agenda di",
            "ja" => "予定",
            "zh" => "日程",
            _ => "Agenda for",
        };
        var date = day.ToString(settings.DateFormatPreference ?? "dd/MM/yyyy", CultureInfo.InvariantCulture);
        return $"{label} {string.Join(", ", people)}: «{title}» · {date} · {time:HH:mm}";
    }

    internal static string Write(PlanReminderOccurrence reminder, IReadOnlyList<string> people, DateTime now, bool late, string? language)
    {
        var code = language?.Split('-', '_')[0].ToLowerInvariant() ?? "es";
        var words = code switch
        {
            "es" => new Words("Recordatorio", "hoy", "mañana", "es-ES", "'el' dddd d 'de' MMMM", "a las", "y", "Este recordatorio llega tarde."),
            "de" => new Words("Erinnerung", "heute", "morgen", "de-DE", "'am' dddd, d. MMMM", "um", "und", "Diese Erinnerung kommt verspätet."),
            "fr" => new Words("Rappel", "aujourd’hui", "demain", "fr-FR", "'le' dddd d MMMM", "à", "et", "Ce rappel arrive en retard."),
            "it" => new Words("Promemoria", "oggi", "domani", "it-IT", "dddd d MMMM", "alle", "e", "Questo promemoria arriva in ritardo."),
            "ja" => new Words("リマインダー", "今日", "明日", "ja-JP", "M月d日", "", "と", "この通知は遅れて届いています。"),
            "zh" => new Words("提醒", "今天", "明天", "zh-CN", "M月d日", "", "和", "此提醒已延迟。"),
            _ => new Words("Reminder", "today", "tomorrow", "en-GB", "'on' dddd d MMMM", "at", "and", "This reminder is late."),
        };
        var culture = CultureInfo.GetCultureInfo(words.Culture);
        var day = (reminder.StartsAt.Date - now.Date).Days switch
        {
            0 => words.Today,
            1 => words.Tomorrow,
            _ => reminder.StartsAt.ToString(words.DateFormat, culture),
        };
        var prefix = code == "es" && reminder.StartsAt.Hour == 1 ? "a la" : words.At;
        var time = reminder.StartsAt.ToString(code == "es" ? "H:mm" : "HH:mm", culture);
        var at = !reminder.HasTime ? "" : prefix == "" ? $" {time}" : $" {prefix} {time}";
        var title = reminder.Title.ReplaceLineEndings(" ").Trim();
        var who = people.Count == 0 ? "" : $"\n{Join(people, words.And)}";
        var note = late ? $"\n({words.Late})" : "";
        return $"{words.Label}: {day}{at}, {title}{who}{note}";
    }

    private sealed record Words(string Label, string Today, string Tomorrow, string Culture, string DateFormat,
        string At, string And, string Late);

    private static string Join(IReadOnlyList<string> people, string and) =>
        people.Count == 1 ? people[0] : $"{string.Join(", ", people.Take(people.Count - 1))} {and} {people[^1]}";
}
