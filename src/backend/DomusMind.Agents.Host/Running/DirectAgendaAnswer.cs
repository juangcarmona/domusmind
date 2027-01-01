using System.Globalization;
using System.Text;
using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Core;

namespace DomusMind.Agents.Host.Running;

internal static class DirectAgendaAnswer
{
    internal static async Task<RunOutcome?> TryAsync(ClaimWorkResponse claim, string text, CoreClient core, CancellationToken ct)
    {
        if (!claim.AllowedTools.Contains(ToolNames.ReadAgenda) || Parse(text) is not { } question)
            return null;

        var result = await core.ReadAgendaAsync(claim.WorkToken, question.Day, ct);
        if (result.Outcome == ToolOutcome.LeaseLost)
            return new RunOutcome.LeaseGone();

        var answer = result.Value is { } data ? Format(data, question.Spanish)
            : question.Spanish ? "No he podido consultar la Agenda en este momento." : "I could not read the Agenda right now.";
        return new RunOutcome.Completed(AgentRunner.Shorten(answer), 0, 0);
    }

    private static (string Day, bool Spanish)? Parse(string text)
    {
        var normalized = string.Concat(text.Normalize(NormalizationForm.FormD)
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark))
            .Trim().Trim('¿', '?', '.', '¡', '!').ToLowerInvariant();
        normalized = string.Join(" ", normalized.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return normalized switch
        {
            "que toca hoy" or "que hay hoy" or "que tenemos hoy" or "que hay en la agenda hoy" or "agenda de hoy"
                or "que hay en la agenda" => ("today", true),
            "que toca manana" or "que hay manana" or "que tenemos manana" or "agenda de manana" => ("tomorrow", true),
            "what's on today" or "what is on today" or "what is on the agenda today" or "today's agenda" => ("today", false),
            "what's on tomorrow" or "what is on tomorrow" or "tomorrow's agenda" => ("tomorrow", false),
            _ => null,
        };
    }

    internal static string Format(AgendaReadToolResponse data, bool spanish)
    {
        if (data.Day is not { } day)
            return spanish ? "No he podido determinar el día de la Agenda. Dime la fecha exacta."
                : "I could not determine the Agenda day. Please give me an exact date.";

        var rows = data.Plans.Select(plan => (Kind: "plan", plan.Title, plan.Time, plan.EndTime, plan.People, plan.Date, plan.EndDate))
            .Concat(data.Entries.Select(item => (item.Kind, item.Title, item.Time, item.EndTime, item.People, Date: day, EndDate: (DateOnly?)null)))
            .OrderBy(row => row.Time is null).ThenBy(row => row.Time).ToArray();

        var output = new StringBuilder(spanish ? $"Agenda del {day:dd/MM/yyyy}" : $"Agenda for {day:yyyy-MM-dd}");
        if (data.GoogleCalendarsExcluded)
            output.Append(spanish ? ". Google Calendar requiere el modelo local; sus citas no se han consultado."
                : ". Google Calendar requires the local model; its entries were not consulted.");
        if (data.CalendarsNotUpdated.Count > 0)
            output.Append(spanish ? ". Calendarios sin actualizar: " : ". Calendars not updated: ")
                .Append(string.Join(", ", data.CalendarsNotUpdated)).Append('.');
        if (rows.Length == 0 && !data.Truncated)
            return output.Append(spanish ? ". No hay entradas." : ". There are no entries.").ToString();

        output.AppendLine().AppendLine();
        foreach (var row in rows)
        {
            var title = row.Title.ReplaceLineEndings(" ");
            var label = Label(row.Kind, spanish);
            var people = row.People.Count == 0 ? "" : $" · {string.Join(", ", row.People)}";
            var dateRange = row.EndDate is { } end && row.Date != end ? $" · {row.Date:dd/MM}–{end:dd/MM}" : "";
            var time = row.Time is { } start ? start.ToString("HH:mm", CultureInfo.InvariantCulture) : "";
            if (row.EndTime is { } until) time += "–" + until.ToString("HH:mm", CultureInfo.InvariantCulture);
            output.Append("- ");
            if (time.Length != 0) output.Append(time).Append(' ');
            output.Append(label);
            if (!string.IsNullOrWhiteSpace(title)) output.Append(" · ").Append(title);
            output.Append(people).Append(dateRange).AppendLine();
        }
        if (data.Truncated) output.AppendLine(spanish ? "Hay más entradas en la Agenda." : "There are more entries in the Agenda.");
        return output.ToString().TrimEnd();
    }

    private static string Label(string kind, bool spanish) => (kind, spanish) switch
    {
        ("external-calendar-entry", true) => "Calendario conectado",
        ("external-calendar-entry", false) => "Connected calendar",
        ("plan", true) => "Plan",
        ("task", true) => "Tarea",
        ("routine", true) => "Rutina",
        ("list", true) => "Lista",
        ("note", true) => "Nota",
        ("Breakfast", true) => "Desayuno",
        ("MidMorningSnack", true) => "Media mañana",
        ("Lunch", true) => "Comida",
        ("AfternoonSnack", true) => "Merienda",
        ("Dinner", true) => "Cena",
        ("MidMorningSnack", false) => "Mid-morning snack",
        ("AfternoonSnack", false) => "Afternoon snack",
        _ => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(kind),
    };
}
