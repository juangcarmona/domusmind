using DomusMind.Modules.Platform.Contracts;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Operation.Contracts;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace DomusMind.Application.Features.Chats.Telegram;

public static class TelegramAnswerText
{
    public static string Render(TelegramReadProjection projection)
    {
        var label = projection.Capability switch { "Agenda" => "Agenda", "Tasks" => "Tareas pendientes", "Lists" => "Listas compartidas", "Areas" => "Áreas", _ => "Consulta" };
        var period = projection.Capability is "Lists" or "Areas" ? "contenido actual" : $"{projection.From:yyyy-MM-dd} al {projection.To:yyyy-MM-dd}";
        var result = new StringBuilder($"{label} · {period} · {projection.TimeZone}\n");
        if (projection.Rows.Count == 0) result.AppendLine("No hay resultados en el alcance autorizado para esta consulta.");
        foreach (var row in projection.Rows)
        {
            var date = row.Date is { } day ? day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "sin fecha";
            var time = row.Time is { } at ? " " + at.ToString("HH:mm", CultureInfo.InvariantCulture) : "";
            var end = row.EndDate is { } until ? $" → {until:yyyy-MM-dd}" + (row.EndTime is { } endAt ? " " + endAt.ToString("HH:mm", CultureInfo.InvariantCulture) : "") : "";
            var parent = row.Parent is null ? "" : SingleLine(row.Parent) + ": ";
            var check = row.Checked is { } done ? done ? "[✓] " : "[ ] " : "";
            var owner = row.PersonName is null ? row.Kind == "Área" ? " · sin responsable disponible" : "" : " · " + SingleLine(row.PersonName);
            result.AppendLine($"• {row.Kind}: {parent}{check}{SingleLine(row.Title)}" +
                (row.Kind is "Lista" or "Elemento" or "Área" && row.Date is null ? "" : $" · {date}{time}{end}") + owner);
        }
        if (projection.Truncated) result.AppendLine(projection.Capability == "Lists"
            ? "Vista parcial: abre Listas en DomusMind para consultar todos los elementos."
            : "Hay más resultados; acota la fecha o los recursos para verlos. Esta respuesta está limitada a 20 elementos.");
        result.Append(projection.Coverage); return result.ToString();
    }

    public static string RenderListCatalog(TelegramReadProjection projection)
    {
        var result = new StringBuilder("Listas compartidas activas\n");
        if (projection.Rows.Count == 0) result.AppendLine("No hay listas compartidas activas en el alcance autorizado.");
        foreach (var list in projection.Rows) result.AppendLine($"• {SingleLine(list.Title)}");
        if (projection.Truncated) result.AppendLine("Vista parcial: abre Listas en DomusMind para consultar todas las listas.");
        return result.ToString();
    }

    public static string RenderAssets(TelegramReadProjection projection, bool propertiesOnly = false)
    {
        var result = new StringBuilder("Mis cosas\n");
        if (projection.Rows.Count == 0) result.AppendLine(propertiesOnly
            ? "No hay viviendas vigentes en el alcance autorizado."
            : "No hay activos vigentes en este hogar.");
        foreach (var asset in projection.Rows)
        {
            var category = asset.Category switch
            {
                "Property" => "Vivienda",
                "Vehicle" => "Vehículo",
                _ => "Activo",
            };
            result.AppendLine($"• {SingleLine(asset.Title)} · {category}");
        }
        if (projection.Truncated) result.AppendLine("Vista parcial: abre Mis cosas en DomusMind para consultar el inventario completo.");
        return result.ToString();
    }

    public static string RenderPendingShopping(TelegramReadProjection projection)
    {
        var result = new StringBuilder("Pendiente de comprar\n");
        var lists = projection.Rows.Where(row => row.Kind == "Lista").ToArray();
        if (lists.Length == 0) result.AppendLine("No hay listas de compra compartidas en el alcance autorizado.");
        foreach (var list in lists)
        {
            result.AppendLine().AppendLine(SingleLine(list.Title));
            var items = projection.Rows.Where(row => row.ResourceId == list.ResourceId && row.Checked == false).ToArray();
            if (items.Length == 0 && !projection.Truncated) result.AppendLine("Sin productos pendientes.");
            foreach (var item in items)
            {
                var quantity = item.Quantity is { Length: > 0 } value ? $" · {SingleLine(value)}" : "";
                result.AppendLine($"• {SingleLine(item.Title)}{quantity}");
            }
        }
        if (projection.Truncated) result.AppendLine("Vista parcial: abre Listas en DomusMind para consultar toda la compra.");
        return result.ToString();
    }

    public static string RenderAgendaDay(TelegramReadProjection projection, bool byPerson = false)
    {
        var day = projection.From.ToString("dddd d 'de' MMMM 'de' yyyy", CultureInfo.GetCultureInfo("es"));
        var result = new StringBuilder($"Agenda · {day} · {projection.TimeZone}\n");
        if (projection.Rows.Count == 0 && !projection.Truncated)
            result.AppendLine("No hay entradas compartidas para este día.");

        if (byPerson)
        {
            foreach (var group in projection.Rows.GroupBy(row => row.PersonName)
                .OrderBy(group => group.Key, StringComparer.CurrentCultureIgnoreCase))
                Append(group.Key is { } name ? SingleLine(name) : "Agenda común", group.OrderBy(row => row.Time), When);
        }
        else
        {
            Append("Todo el día", projection.Rows.Where(row => row.Time is null && AllDay(row)), _ => "");
            Append("En curso", projection.Rows.Where(row => row.Time is not null && row.Date < projection.From),
                row => $"Desde {row.Date:yyyy-MM-dd} {row.Time:HH:mm} · ");
            Append("Por hora", projection.Rows.Where(row => row.Time is not null && row.Date >= projection.From)
                .OrderBy(row => row.Time), row => row.EndTime is { } end ? $"{row.Time:HH:mm}–{end:HH:mm} · " : $"{row.Time:HH:mm} · ");
            Append("Sin hora", projection.Rows.Where(row => row.Time is null && !AllDay(row)), _ => "");
        }

        if (projection.Truncated)
            result.AppendLine("Vista parcial: abre la Agenda de DomusMind para consultar el día completo.");
        return result.Append(projection.Coverage).ToString();

        string When(TelegramReadRow row) => row.Time is not { } start ? AllDay(row) ? "Todo el día · " : "Sin hora · "
            : row.Date < projection.From ? $"Desde {row.Date:yyyy-MM-dd} {start:HH:mm} · "
            : row.EndTime is { } end ? $"{start:HH:mm}–{end:HH:mm} · " : $"{start:HH:mm} · ";

        static bool AllDay(TelegramReadRow row) => row.Kind is "Plan" or TelegramReadRow.CalendarKind;

        void Append(string heading, IEnumerable<TelegramReadRow> rows, Func<TelegramReadRow, string> when)
        {
            var entries = rows.ToArray();
            if (entries.Length == 0) return;
            result.AppendLine().AppendLine(heading);
            foreach (var row in entries)
            {
                var source = row.Parent is { } parent ? "Lista " + SingleLine(parent) : row.Kind;
                var owner = row.PersonName is { } name ? " · " + SingleLine(name) : "";
                result.AppendLine($"• {when(row)}{SingleLine(row.Title)} ({source}){owner}");
            }
        }
    }

    public static string Context(TelegramReadProjection projection)
    {
        var minimized = new { projection.Capability, projection.From, projection.To, projection.TimeZone,
            Rows = projection.Rows.Select(x => new { x.Kind, x.Title, x.Date, x.Time, x.EndDate, x.EndTime, x.Parent, x.Checked, x.PersonName }),
            projection.Truncated, projection.Coverage };
        var context = JsonSerializer.Serialize(minimized);
        if (context.Length > 16000) throw new TelegramOperationException("read_context_too_large");
        return context;
    }

    public static IReadOnlyList<string> Parts(string attribution, string body, string? appReadUrl = null,
        string readLabel = "Consulta DomusMind", bool requireComplete = false)
    {
        attribution = SingleLine(attribution);
        if (attribution.Length > 512) throw new TelegramOperationException("attribution_invalid");
        var readHint = appReadUrl is null ? "" : $"\n{readLabel}: {appReadUrl}";
        var maximum = 3500 - attribution.Length - 20; var chunks = new List<string>(); var current = new StringBuilder();
        var elements = StringInfo.GetTextElementEnumerator(body);
        while (elements.MoveNext())
        {
            var element = elements.GetTextElement();
            if (element.Length > maximum) return requireComplete ? [] : [attribution + "\nLa respuesta necesita una consulta más breve." + readHint];
            if (current.Length + element.Length > maximum)
            {
                var text = current.ToString(); var cut = WordBoundary(text);
                chunks.Add(text[..cut]); current.Clear().Append(text[cut..]);
            }
            current.Append(element);
            if (chunks.Count >= 4) return requireComplete ? [] : [attribution + "\nLa respuesta es demasiado extensa. Acota la consulta." + readHint];
        }
        if (current.Length > 0) chunks.Add(current.ToString());
        if (chunks.Count == 0) chunks.Add("No hay información autorizada para responder.");
        return chunks.Select((chunk, index) => attribution + "\n" + (chunks.Count > 1 ? $"({index + 1}/{chunks.Count})\n" : "") + chunk).ToArray();
    }
    private static int WordBoundary(string text)
    {
        var lastWord = 0; var lastParagraph = 0; var offset = 0;
        var elements = StringInfo.GetTextElementEnumerator(text);
        while (elements.MoveNext())
        {
            var element = elements.GetTextElement(); offset += element.Length;
            if (element.Contains('\n')) lastParagraph = offset;
            if (char.IsWhiteSpace(element[0])) lastWord = offset;
        }
        return lastParagraph > text.Length / 2 ? lastParagraph : lastWord > text.Length / 2 ? lastWord : text.Length;
    }
    public static string SingleLine(string value) => new(value.Select(c => char.IsControl(c) ? ' ' : c).ToArray());
}


public sealed record TelegramSpecialistProvenance(string Source, string ExecutionId, string Model);

public sealed record TelegramProducedAnswer(IReadOnlyList<string> Parts, string Producer,
    Guid? TargetId = null, string? Model = null, bool FallbackOccurred = false, IReadOnlyList<GroupDocumentEvidence>? DocumentEvidence = null,
    TelegramSpecialistProvenance? Specialist = null,
    IReadOnlyList<TelegramShoppingEvidence>? ShoppingEvidence = null, DateTime? OfferExpiresAtUtc = null,
    bool IsFamilyTimePrompt = false, TelegramAgendaActionEvidence? AgendaActionEvidence = null, IReadOnlyList<TelegramInlineButton>? Buttons = null, TelegramOwlCompletion? Owl = null,
    IReadOnlyList<HomeReadRevision>? HomeDisclosure = null, IReadOnlyList<RememberedFactVersion>? FactEvidence = null,
    IReadOnlyList<TelegramToolEvidence>? ToolEvidence = null, long? FamilyActionRevision = null, bool IsFamilyPolicyOffer = false, Guid? ConversationGrantId = null);
