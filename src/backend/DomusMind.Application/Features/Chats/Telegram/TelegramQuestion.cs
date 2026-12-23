using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramQuestion(string? Capability, DateOnly From, DateOnly To, bool IsAction,
    bool NeedsInference, string? Clarification, bool HasExplicitPeriod = false, bool PendingShopping = false,
    bool RequestsHerd = false, bool ListCatalog = false, bool PropertiesOnly = false,
    TelegramAgendaSubject? Subject = null, bool ByMember = false, bool IncludesPersonalCalendars = false)
{
    public static TelegramQuestion Parse(string original, TimeZoneInfo zone, DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var text = Normalize(Regex.Replace(original, @"@[\p{L}\p{N}_]{1,32}", "", RegexOptions.CultureInvariant));
        if (Regex.IsMatch(text, @"\b(anade|anademe|anadir|agrega|crea|creame|crear|borra|borrar|elimina|cancela|marca|asigna|asignar|programa|reprograma|reprogramar|modifica|cambia|actualiza|actualizar|mueve|mover|anota|anotar|apunta|apuntar|pon|poner|edita|editar|quita|quitar|pospon|posponer|aplaza|aplazar|termina|terminar|completar|recuerda|recuerdame|avisame|create|add|delete|update|schedule|complete)\b|\bya\s+estan?\s+comprad[oa]s?\b"))
            return new(null, today, today, true, false, null);
        var requestsHerd = Regex.IsMatch(text, @"^\W*shepherd\b");
        var period = TelegramQuestionPeriod.Read(text, today);
        // A weekday or a date counts only in a question. "Tengo dentista el jueves" asks for a new Plan.
        // "¿Puedes meter una cena el jueves?" also asks for a change, unless it asks what there is.
        var asks = original.Contains('?') && (Regex.IsMatch(text, @"\bque\s+(?:\w+\s+)?(?:hay|toca|tengo|tenemos|tienen?)\b")
                || !Regex.IsMatch(text, @"\b(?:puedes?|podeis|podrias?|quieres|meter|metes?|apuntas|apuntes|reservar?|reservas|organizar?|organizas)\b")) || Regex.IsMatch(period.Remaining,
            @"^\W*(?:(?:el|la|los|y|oye|hola|dime|para|en|a|ver)\W+)*(?:que|quien|quienes|como)\b");
        var agenda = Regex.IsMatch(text, @"\b(agenda|planes|plan|evento|eventos|calendario|calendar)\b") || period.HasRelativeDay
            || asks && period.IsExplicit || Regex.IsMatch(text, @"\bque\s+(?:nos\s+|me\s+)?(?:toca|tengo|tenemos)\b|\bque\s+tienen?\s+\w+(?:\s+y\s+\w+)?\W*$");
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
        var capability = capabilities[0]; var from = period.From; var to = period.To;
        var pendingShopping = shopping && capability == "Lists" && Regex.IsMatch(text, @"\b(falta|faltan|queda|quedan|pendiente|pendientes)\b");
        var listCatalog = !pendingShopping && capability == "Lists"
            && Regex.IsMatch(text, @"\b(que|cuales|cuantas)\s+listas\b")
            && !Regex.IsMatch(text, @"\b(elementos|productos|contienen|contenido)\b");
        if (period.IsInvalid && capability is ("Agenda" or "Tasks")) return Invalid(capability, today);
        // The Agenda without a day is about today. Tasks without a day keep their month.
        if (capability == "Tasks" && !period.IsExplicit) to = today.AddDays(30);
        return new(capability, from, to, false, requestsHerd || Regex.IsMatch(text,
            @"\b(recomienda|aconseja|prioriza|compara|explica|recommend|suggest|compare|explain)\b|\bpor que\b"), null, period.IsExplicit,
            pendingShopping, requestsHerd, listCatalog, properties && capability == "Assets",
            capability == "Agenda" ? TelegramAgendaSubject.Read(period.Remaining) : null,
            capability == "Agenda" && Regex.IsMatch(text, @"\b(por|a)\s+(persona|personas|miembro|miembros)\b|\bcada\s+(uno|una|cual|persona|miembro)\b|\blibres?\b"));
    }
    private static TelegramQuestion Invalid(string capability, DateOnly today) => new(capability, today, today, false, false,
        "No entiendo bien qué día quieres. Di un día, como «el jueves» o «14 de enero», o un intervalo de hasta 31 días.");
    internal static string Normalize(string value) => new(value.ToLowerInvariant().Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
}
