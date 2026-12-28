using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramQuestion(string? Capability, DateOnly From, DateOnly To, bool IsAction,
    bool NeedsInference, string? Clarification, bool HasExplicitPeriod = false, bool PendingShopping = false,
    bool RequestsHerd = false, bool ListCatalog = false, bool PropertiesOnly = false)
{
    public static TelegramQuestion Parse(string original, TimeZoneInfo zone, DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var text = Normalize(Regex.Replace(original, @"@[\p{L}\p{N}_]{1,32}", "", RegexOptions.CultureInvariant));
        if (Regex.IsMatch(text, @"\b(anade|anademe|anadir|agrega|crea|creame|crear|borra|borrar|elimina|cancela|marca|asigna|asignar|programa|reprograma|reprogramar|modifica|cambia|actualiza|actualizar|mueve|mover|anota|anotar|apunta|apuntar|pon|poner|edita|editar|quita|quitar|pospon|posponer|aplaza|aplazar|termina|terminar|completar|recuerda|recuerdame|avisame|create|add|delete|update|schedule|complete)\b|\bya\s+estan?\s+comprad[oa]s?\b"))
            return new(null, today, today, true, false, null);
        var requestsHerd = Regex.IsMatch(text, @"^\W*shepherd\b");
        var agenda = Regex.IsMatch(text, @"\b(agenda|planes|plan|evento|eventos|calendario|calendar|hoy|manana|today|tomorrow)\b");
        var shopping = Regex.IsMatch(text, @"\b(compra|compras|comprar)\b");
        var tasks = Regex.IsMatch(text, @"\b(tarea|tareas|task|tasks)\b") ||
            !shopping && Regex.IsMatch(text, @"\bpendientes\b");
        var lists = shopping || Regex.IsMatch(text, @"\b(lista|listas|list|lists)\b");
        var areas = Regex.IsMatch(text, @"\b(area|areas|responsabilidades|responsable|responsables|responsibility|responsibilities)\b");
        var properties = Regex.IsMatch(text, @"\b(casa|casas|vivienda|viviendas)\b");
        var assets = properties || Regex.IsMatch(text, @"\b(inventario|activos|mis cosas|nuestras cosas|vehiculo|asset|assets|inventory)\b");
        var capabilities = new List<string>();
        if (tasks) capabilities.Add("Tasks"); if (lists) capabilities.Add("Lists"); if (areas) capabilities.Add("Areas"); if (assets) capabilities.Add("Assets");
        if (Regex.IsMatch(text, @"\b(agenda|planes|plan|evento|eventos|calendario|calendar)\b") || agenda && capabilities.Count == 0) capabilities.Add("Agenda");
        if (capabilities.Count != 1) return new(null, today, today, false, false,
            "Indica una consulta de Agenda, compras, listas compartidas, Mis cosas, tareas o áreas. Por ejemplo: ¿qué hay hoy en la agenda?");
        if (Regex.IsMatch(text, @"\b(completadas|completados|terminadas|canceladas|cancelados|completed|cancelled)\b"))
            return new(null, today, today, false, false, "Esta consulta muestra planes programados y tareas pendientes. Indica una consulta de ese alcance.");
        var capability = capabilities[0]; var from = today; var to = today;
        var pendingShopping = shopping && capability == "Lists" && Regex.IsMatch(text, @"\b(falta|faltan|queda|quedan|pendiente|pendientes)\b");
        var listCatalog = !pendingShopping && capability == "Lists"
            && Regex.IsMatch(text, @"\b(que|cuales|cuantas)\s+listas\b")
            && !Regex.IsMatch(text, @"\b(elementos|productos|contienen|contenido)\b");
        var explicitPeriod = Regex.IsMatch(text, @"\b(hoy|manana|today|tomorrow|semana|week)\b|\b\d{4}-\d{2}-\d{2}\b|\b\d{1,4}\s*dias?\b");
        try
        {
            var dates = Regex.Matches(text, @"\b\d{4}-\d{2}-\d{2}\b").Select(x => x.Value).ToArray();
            if (dates.Length > 2 || dates.Any(x => !DateOnly.TryParseExact(x, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)))
                return Invalid(today);
            if (dates.Length > 0) { from = DateOnly.ParseExact(dates[0], "yyyy-MM-dd", CultureInfo.InvariantCulture); to = dates.Length == 2 ? DateOnly.ParseExact(dates[1], "yyyy-MM-dd", CultureInfo.InvariantCulture) : from; }
            else if (Regex.IsMatch(text, @"\b(manana|tomorrow)\b")) from = to = today.AddDays(1);
            else if (Regex.IsMatch(text, @"\b(semana|week)\b")) to = today.AddDays(6);
            else if (!Regex.IsMatch(text, @"\b(hoy|today)\b") && capability is "Agenda" or "Tasks") to = today.AddDays(capability == "Tasks" ? 30 : 6);
            var count = Regex.Match(text, @"\b(\d{1,4})\s*dias?\b");
            if (dates.Length == 0 && count.Success)
            {
                var days = int.Parse(count.Groups[1].Value, CultureInfo.InvariantCulture);
                if (days is < 1 or > 31) return Invalid(today);
                to = from.AddDays(days - 1);
            }
            if (to < from || to.DayNumber - from.DayNumber > 30 || to == DateOnly.MaxValue) return Invalid(today);
        }
        catch (ArgumentOutOfRangeException) { return Invalid(today); }
        return new(capability, from, to, false, requestsHerd || Regex.IsMatch(text,
            @"\b(recomienda|aconseja|prioriza|compara|explica|recommend|suggest|compare|explain)\b|\bpor que\b"), null, explicitPeriod,
            pendingShopping, requestsHerd, listCatalog, properties && capability == "Assets");
    }
    private static TelegramQuestion Invalid(DateOnly today) => new(null, today, today, false, false,
        "Indica una fecha o un intervalo de hasta 31 días con formato AAAA-MM-DD.");
    private static string Normalize(string value) => new(value.ToLowerInvariant().Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
}
