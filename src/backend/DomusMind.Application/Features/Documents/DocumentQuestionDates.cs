using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Documents;

internal sealed record ResolvedDocumentQuestion(string Text, string? DateLabel = null);

internal static partial class DocumentQuestionDates
{
    internal static async Task<ResolvedDocumentQuestion> ResolveAsync(IDomusMindDbContext? db, Guid familyId,
        string question, string locale, DateTimeOffset askedAtUtc, CancellationToken ct)
    {
        if (!DocumentAnswerEvidence.RequiresConcreteDate(question)) return new(question);
        if (db is null || askedAtUtc == default) throw DateRequired();

        var id = FamilyId.From(familyId);
        var zoneId = await db.Set<Domain.Family.Family>().AsNoTracking().Where(family => family.Id == id)
            .Select(family => family.TimeZoneId).SingleOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(zoneId)) throw DateRequired();
        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId); }
        catch (Exception error) when (error is TimeZoneNotFoundException or InvalidTimeZoneException)
        { throw DateRequired(); }

        return Resolve(question, locale, DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(askedAtUtc, zone).Date));
    }

    internal static ResolvedDocumentQuestion Resolve(string question, string locale, DateOnly householdDate)
    {
        var spanish = locale.StartsWith("es", StringComparison.OrdinalIgnoreCase);
        var culture = CultureInfo.GetCultureInfo(spanish ? "es-ES" : "en-GB");
        var format = spanish ? "dddd, d 'de' MMMM 'de' yyyy" : "dddd, d MMMM yyyy";
        var days = new HashSet<DateOnly>();
        var normalized = Regex.Replace(question.Normalize(), @"\s+", " ");
        var resolved = DayReference().Replace(normalized, match =>
        {
            var value = match.Value.ToLowerInvariant();
            var offset = value switch
            {
                "tomorrow" or "mañana" or "manana" => 1,
                "yesterday" or "ayer" or "anoche" => -1,
                "anteayer" or "antier" or "the day before yesterday" => -2,
                _ => 0,
            };
            var day = householdDate.AddDays(offset);
            days.Add(day);
            var detail = value switch
            {
                "tonight" or "esta noche" or "anoche" => spanish ? "la noche del " : "the evening of ",
                "this morning" or "esta mañana" or "esta manana" => spanish ? "la mañana del " : "the morning of ",
                "this afternoon" or "esta tarde" => spanish ? "la tarde del " : "the afternoon of ",
                _ => spanish ? "el " : "on ",
            };
            return detail + day.ToString(format, culture);
        });
        if (days.Count == 0 || DocumentAnswerEvidence.RequiresConcreteDate(resolved)) throw DateRequired();
        if (Encoding.UTF8.GetByteCount(resolved) > 2048)
            throw new DocumentException(400, "invalid_document_question");
        return new(resolved, string.Join("; ", days.Order().Select(day => day.ToString(format, culture))));
    }

    private static DocumentException DateRequired() => new(422, "document_question_date_required");

    [GeneratedRegex(@"\b(?:the day before yesterday|this morning|this afternoon|esta ma[nñ]ana|esta tarde|esta noche|anteayer|antier|yesterday|tomorrow|tonight|today|anoche|ayer|hoy)\b"
        + @"|(?<!la )(?<!media )(?<!media-)\bma[nñ]ana\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DayReference();
}
