using System.Globalization;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>The words of a reminder in the family group, in the language of the household.</summary>
internal static class TelegramReminderText
{
    internal static string NoticeReceipt(TelegramReminderRecord row, HouseholdSettings settings)
    {
        var language = settings.PrimaryLanguageCode?.Split('-', '_')[0].ToLowerInvariant();
        var copy = language switch
        {
            "es" => new ReceiptWords("Aviso de Plan en Telegram", "Entrega confirmada", "No se pudo enviar", "Entrega incierta", "No se envió",
                "Telegram aplicó el límite de envíos", "Telegram rechazó el envío", "El permiso de Agenda ya no es válido"),
            "de" => new ReceiptWords("Terminmitteilung in Telegram", "Zustellung bestätigt", "Versand fehlgeschlagen", "Zustellung ungewiss", "Nicht gesendet",
                "Telegram hat das Sendelimit erreicht", "Telegram hat die Nachricht abgelehnt", "Die Kalenderfreigabe ist nicht mehr gültig"),
            "fr" => new ReceiptWords("Avis de plan sur Telegram", "Envoi confirmé", "Échec de l’envoi", "Envoi incertain", "Non envoyé",
                "Limite d’envoi de Telegram atteinte", "Telegram a refusé le message", "L’accès à l’agenda n’est plus valide"),
            "it" => new ReceiptWords("Avviso di piano su Telegram", "Consegna confermata", "Invio non riuscito", "Consegna incerta", "Non inviato",
                "Limite di invio di Telegram raggiunto", "Telegram ha rifiutato il messaggio", "L’accesso all’agenda non è più valido"),
            "ja" => new ReceiptWords("Telegramの予定通知", "送信確認済み", "送信失敗", "送信結果不明", "未送信",
                "Telegramの送信制限に達しました", "Telegramが送信を拒否しました", "予定表のアクセス許可が無効です"),
            "zh" => new ReceiptWords("Telegram 计划通知", "已确认送达", "发送失败", "送达状态不明", "未发送",
                "已达到 Telegram 发送限制", "Telegram 拒绝了消息", "日程访问权限已失效"),
            _ => new ReceiptWords("Telegram Plan notice", "Delivery confirmed", "Delivery failed", "Delivery uncertain", "Not sent",
                "Telegram rate limit reached", "Telegram rejected the message", "Agenda access is no longer valid"),
        };
        var state = row.State switch
        {
            "Confirmed" => copy.Confirmed,
            "Failed" => copy.Failed,
            "Skipped" => copy.Skipped,
            _ => copy.Uncertain,
        };
        var reason = row.Reason switch
        {
            "rate_limited" => copy.Limited,
            "request_rejected" or "bot_access_denied" => copy.Rejected,
            "authorization_revoked" => copy.Revoked,
            _ => null,
        };
        var date = row.PlanStartsAt.ToString(settings.DateFormatPreference ?? "dd/MM/yyyy", CultureInfo.InvariantCulture);
        return $"{copy.Label} · {date} · {state}" + (reason is null ? "" : $" · {reason}");
    }

    private sealed record ReceiptWords(string Label, string Confirmed, string Failed, string Uncertain, string Skipped,
        string Limited, string Rejected, string Revoked);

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
