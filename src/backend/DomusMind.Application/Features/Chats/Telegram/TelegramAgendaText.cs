using System.Globalization;
using System.Text;

namespace DomusMind.Application.Features.Chats.Telegram;

// The complete Agenda as a plain list. It needs no agent (BR-DIRECT-READS-WITHOUT-AGENTS).
public static class TelegramAgendaText
{
    // Room for the heading and closing lines inside the four messages that one answer may use.
    private const int MaximumLength = 11_500;
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es");

    public static string Render(TelegramReadProjection projection, bool byMember = false)
    {
        var asked = projection.People.Where(person => projection.AskedPeople.Contains(person.Id)).Select(Name).ToArray();
        var title = asked.Length == 0 ? "Agenda" : "Agenda de " + string.Join(" y ", asked);
        var oneDay = projection.From == projection.To;
        var result = new StringBuilder(oneDay ? $"{title} · {Day(projection.From, true)} · {projection.TimeZone}\n"
            : $"{title} · del {Day(projection.From, true)} al {Day(projection.To, true)} · {projection.TimeZone}\n");
        if (oneDay)
        {
            if (byMember) AppendMembers(result, projection, projection.From);
            else AppendDay(result, projection.Rows, projection.From);
            if (projection.Rows.Count == 0 && !projection.Truncated && !byMember)
                result.AppendLine(asked.Length == 0 ? "No hay entradas compartidas para este día." : "No hay nada apuntado para este día.");
        }
        else AppendPeriod(result, projection, byMember);

        var cut = result.Length > MaximumLength;
        if (cut)
        {
            var kept = result.ToString(0, MaximumLength); result.Clear().AppendLine(kept[..kept.LastIndexOf('\n')].TrimEnd()).AppendLine();
        }
        if (cut || projection.Truncated)
            result.AppendLine("Vista parcial: abre la Agenda de DomusMind para consultar " + (oneDay ? "el día completo." : "todos los días."));
        foreach (var person in projection.People.Where(person => projection.UnreadCalendars.Contains(person.Id)))
            result.AppendLine($"Puede faltar algo: no he podido leer al día el calendario personal de {Name(person)}.");
        return result.Append(projection.Coverage).ToString();
    }

    private static void AppendPeriod(StringBuilder result, TelegramReadProjection projection, bool byMember)
    {
        var empty = 0;
        for (var day = projection.From; day <= projection.To; day = day.AddDays(1))
        {
            var rows = projection.Rows.Where(row => On(row, day)).ToArray();
            if (rows.Length == 0 && !byMember) { empty++; continue; }
            result.AppendLine().AppendLine($"— {Day(day, false)} —");
            if (byMember) AppendMembers(result, projection, day); else AppendDay(result, rows, day);
        }
        if (empty > 0 && !projection.Truncated)
            result.AppendLine().AppendLine(projection.Rows.Count == 0 ? "No hay nada apuntado en esos días." : "Los demás días no tienen nada apuntado.");
    }

    private static void AppendMembers(StringBuilder result, TelegramReadProjection projection, DateOnly day)
    {
        var rows = projection.Rows.Where(row => On(row, day)).ToArray();
        // Nobody is listed twice, and what belongs to nobody in particular is not lost.
        var household = rows.Where(row => row.People is null or { Count: 0 }
            || !row.People.Any(id => projection.People.Any(person => person.Id == id))).ToArray();
        var shown = projection.AskedPeople.Count == 0 ? projection.People : projection.People.Where(person => projection.AskedPeople.Contains(person.Id));
        foreach (var person in shown)
        {
            var own = rows.Where(row => row.People?.Contains(person.Id) == true).ToArray();
            if (person.IsPet && own.Length == 0 && projection.AskedPeople.Count == 0) continue;
            result.AppendLine().AppendLine(Name(person));
            if (own.Length > 0) AppendRows(result, own, day);
            else if (projection.Truncated) result.AppendLine("• Vista parcial");
            else result.AppendLine(projection.UnreadCalendars.Contains(person.Id) ? "• Nada apuntado en DomusMind"
                // A household Plan may need everybody, so nobody is called free on that day.
                : household.Any(row => row.Kind == "Plan") ? "• Nada propio" : "• Libre");
        }
        if (household.Length == 0) return;
        result.AppendLine().AppendLine("Para toda la casa");
        AppendRows(result, household, day);
    }

    private static void AppendRows(StringBuilder result, IEnumerable<TelegramReadRow> rows, DateOnly day)
    {
        foreach (var row in rows.OrderBy(row => row.Time is null ? 0 : 1).ThenBy(row => row.Date < day ? TimeOnly.MinValue : row.Time))
            result.AppendLine($"• {When(row, day)}{TelegramAnswerText.SingleLine(row.Title)} ({Source(row)})");
    }

    private static void AppendDay(StringBuilder result, IReadOnlyList<TelegramReadRow> all, DateOnly day)
    {
        var rows = all.Where(row => On(row, day)).ToArray();
        Append("Todo el día", rows.Where(row => row.Time is null && IsCalendar(row)));
        Append("En curso", rows.Where(row => row.Time is not null && row.Date < day));
        Append("Por hora", rows.Where(row => row.Time is not null && !(row.Date < day)).OrderBy(row => row.Time));
        Append("Sin hora", rows.Where(row => row.Time is null && !IsCalendar(row)));

        void Append(string heading, IEnumerable<TelegramReadRow> entries)
        {
            var section = entries.ToArray();
            if (section.Length == 0) return;
            result.AppendLine().AppendLine(heading);
            foreach (var row in section)
                result.AppendLine($"• {When(row, day)}{TelegramAnswerText.SingleLine(row.Title)} ({Source(row)})"
                    + (row.PersonName is { } name ? " · " + TelegramAnswerText.SingleLine(name) : ""));
        }
    }

    private static string When(TelegramReadRow row, DateOnly day)
    {
        if (row.Time is null) return "";
        var until = row.EndTime is { } end && (row.EndDate ?? row.Date) == day ? end.ToString("HH:mm", CultureInfo.InvariantCulture) : null;
        if (row.Date < day) return $"Desde {row.Date:yyyy-MM-dd} {row.Time:HH:mm}" + (until is null ? "" : $" hasta {until}") + " · ";
        if (row.EndTime is not null && row.EndDate > row.Date)
            return $"{row.Time:HH:mm} hasta {row.EndDate:yyyy-MM-dd} {row.EndTime:HH:mm} · ";
        return until is null ? $"{row.Time:HH:mm} · " : $"{row.Time:HH:mm}–{until} · ";
    }

    private static bool On(TelegramReadRow row, DateOnly day) => row.Date is null || row.Date <= day && (row.EndDate ?? row.Date) >= day;
    private static bool IsCalendar(TelegramReadRow row) => row.Kind is "Plan" or TelegramPersonalCalendars.Kind;
    private static string Source(TelegramReadRow row) => row.Parent is { } parent ? "Lista " + TelegramAnswerText.SingleLine(parent) : row.Kind;
    private static string Name(TelegramAgendaMember person) => TelegramAnswerText.SingleLine(person.DisplayName);
    private static string Day(DateOnly day, bool year) => day.ToString(year ? "dddd d 'de' MMMM 'de' yyyy" : "dddd d 'de' MMMM", Spanish);
}
