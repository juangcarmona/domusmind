using System.Globalization;
using System.Text;
using DomusMind.Application.Features.Chats.Telegram;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal static class TelegramAssignmentText
{
    internal static string Agenda(TelegramReadProjection projection)
    {
        if (projection.Rows.Count == 0) return TelegramAnswerText.RenderAgendaDay(projection);

        var date = projection.From.ToString("dddd d 'de' MMMM 'de' yyyy", CultureInfo.GetCultureInfo("es"));
        var result = new StringBuilder($"Agenda · {date} · {projection.TimeZone}\n");
        foreach (var group in projection.Rows.GroupBy(row => row.PersonName)
            .OrderBy(group => group.Key, StringComparer.CurrentCultureIgnoreCase))
        {
            result.AppendLine().AppendLine(group.Key is { } name ? TelegramAnswerText.SingleLine(name) : "Agenda común");
            foreach (var row in group.OrderBy(row => row.Time))
            {
                var source = row.Parent is { } list ? "Lista " + TelegramAnswerText.SingleLine(list) : row.Kind;
                result.AppendLine($"• {When(row, projection.From)}{TelegramAnswerText.SingleLine(row.Title)} ({source})");
            }
        }
        return result.Append(projection.Coverage).ToString();
    }

    private static string When(TelegramReadRow row, DateOnly day)
    {
        if (row.Time is not { } start)
            return row.Kind is "Plan" or TelegramReadRow.CalendarKind ? "Todo el día · " : "Sin hora · ";
        if (row.Date < day) return $"Desde {row.Date:yyyy-MM-dd} {start:HH:mm} · ";
        return row.EndTime is { } end ? $"{start:HH:mm}–{end:HH:mm} · " : $"{start:HH:mm} · ";
    }

    internal static IReadOnlyList<string> CompleteParts(string agent, string body)
    {
        var prefix = TelegramAnswerText.SingleLine(agent) + "\n";
        var parts = TelegramAnswerText.Parts(agent, body);
        var content = new StringBuilder();
        for (var index = 0; index < parts.Count; index++)
        {
            var header = parts.Count > 1 ? prefix + $"({index + 1}/{parts.Count})\n" : prefix;
            if (!parts[index].StartsWith(header, StringComparison.Ordinal)) return [];
            content.Append(parts[index].AsSpan(header.Length));
        }
        return content.ToString() == body ? parts : [];
    }
}
