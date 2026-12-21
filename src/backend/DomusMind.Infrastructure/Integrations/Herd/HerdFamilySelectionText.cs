using DomusMind.Application.Abstractions.Integrations.Herd;

namespace DomusMind.Infrastructure.Integrations.Herd;

internal static class HerdFamilySelectionText
{
    private const string NoMatch = "Shepherd no identificó entradas pertinentes en los datos recibidos.";
    private const string Incomplete = "La fuente indica que la vista es parcial.";

    internal static bool Matches(string operation, DateOnly? date, string? timeZone, List<string> expectedRows,
        HerdFamilySynthesisResult result)
    {
        var title = operation == "agenda" ? FormattableString.Invariant($"Agenda · {date:yyyy-MM-dd} · {timeZone}")
            : "Listas compartidas";
        var lines = result.Text.Split('\n');
        if (lines.Length < 2 || lines[0] != title) return false;

        var end = lines.Length;
        if (result.Status == "incomplete")
        {
            if (lines[^1] != Incomplete) return false;
            end--;
        }

        if (end == 2 && lines[1] == NoMatch) return result.Status is "no-match" or "incomplete";
        if (result.Status == "no-match" || end < 2) return false;

        // Remove one matching occurrence at a time. A legitimate projection can contain
        // different entries with the same displayed value.
        for (var index = 1; index < end; index++)
        {
            if (!expectedRows.Remove(lines[index])) return false;
        }
        return true;
    }
}
