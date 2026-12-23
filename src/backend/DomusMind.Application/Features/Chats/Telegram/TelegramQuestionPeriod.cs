using System.Globalization;
using System.Text.RegularExpressions;

namespace DomusMind.Application.Features.Chats.Telegram;

// Reads the days named in normalized text (lower case, no diacritics). Remaining is the text without them.
internal sealed record TelegramQuestionPeriod(DateOnly From, DateOnly To, bool IsExplicit, bool IsInvalid,
    bool HasRelativeDay, string Remaining)
{
    private const string Months = "enero|febrero|marzo|abril|mayo|junio|julio|agosto|septiembre|setiembre|octubre|noviembre|diciembre";
    private const string Weekdays = "lunes|martes|miercoles|jueves|viernes|sabado|domingo";
    private const string Numbers = "un|una|dos|tres|cuatro|cinco|seis|siete";
    // Stands for "esta tarde" and similar. It is today, but on its own it does not make a sentence a question.
    private const string PartOfToday = "estapartedeldia";
    private const string NotADate = $@"(?!\s+de\s+(?:{Months})\b|\s*[:/h-]?\d|\s*(?:horas?|personas?)\b)";
    private static readonly string[] MonthNames = ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio",
        "agosto", "septiembre", "octubre", "noviembre", "diciembre"];
    private static readonly Regex Days = new(
        @"(?<iso>\b\d{4}-\d{2}-\d{2}\b)" +
        @"|\b(?<d>\d{1,2})/(?<m>\d{1,2})(?:/(?<y>\d{4}))?\b" +
        $@"|\b(?<d>\d{{1,2}}|primero|uno)\s+de\s+(?<month>{Months})(?:\s+del?\s+(?<y>\d{{4}}))?\b" +
        $@"|\b(?:(?:{Weekdays}|el)\s+)?dia\s+(?<monthDay>\d{{1,2}})\b{NotADate}" +
        $@"|\b(?:{Weekdays}|el)\s+(?<monthDay>\d{{1,2}})\b{NotADate}" +
        $@"|\bdentro\s+de\s+(?<ahead>\d{{1,3}}|{Numbers})\s+(?<unit>dias?|semanas?)\b" +
        $@"|\b(?<relative>pasado\s+manana|antes\s+de\s+ayer|anteayer|ayer|yesterday|hoy|today|manana|tomorrow|{PartOfToday})\b" +
        $@"|\b(?:este\s+)?(?<next>proximo\s+)?(?<weekday>{Weekdays})(?<next>\s+que\s+viene|\s+proximo)?(?<last>\s+pasado(?!\s+manana))?\b", RegexOptions.CultureInvariant);

    public static TelegramQuestionPeriod Read(string text, DateOnly today)
    {
        // "Por la mañana" is a time of day. "Esta mañana" and "esta noche" are today.
        text = Regex.Replace(text, @"\b(?:por|de|en|a)\s+la\s+manana\b", " ");
        text = Regex.Replace(text, @"\besta\s+(?:manana|tarde|noche)\b", $" {PartOfToday} ");
        // "Del 4 al 8 de enero" names the month once.
        text = Regex.Replace(text, $@"\b(\d{{1,2}})\s+(al?|y|hasta(?:\s+el)?)\s+(?:el\s+)?(\d{{1,2}})\s+de\s+({Months})((?:\s+del?\s+\d{{4}})?)\b", "$1 de $4$5 $2 $3 de $4$5");
        try { return ReadDays(text, today); }
        catch (ArgumentOutOfRangeException) { return Invalid(today, text); }
    }

    private static TelegramQuestionPeriod ReadDays(string text, DateOnly today)
    {
        var weekend = Regex.Match(text, @"\b(?:este\s+)?(?<next>proximo\s+)?(?:fin\s+de\s+semana|finde)(?:(?<next>\s+que\s+viene)|(?<last>\s+pasado))?\b");
        var otherWeek = weekend.Success ? Match.Empty : Regex.Match(text, @"\b(?:(?<next>proxima\s+semana)|semana\s+(?:(?<next>que\s+viene|proxima)|(?<last>pasada)))\b");
        var week = weekend.Success || otherWeek.Success ? Match.Empty : Regex.Match(text, @"\b(?:esta\s+)?(?:semana|week)\b");
        var phrase = weekend.Success ? weekend : otherWeek.Success ? otherWeek : week;
        if (phrase.Success) text = text.Remove(phrase.Index, phrase.Length).Insert(phrase.Index, " ");

        var found = Days.Matches(text).ToArray();
        var remaining = Days.Replace(text, " ");
        var monday = today.AddDays((otherWeek.Groups["last"].Success ? -7 : 7) - Offset(today.DayOfWeek));
        var named = new List<(Match Match, DateOnly Day)>();
        for (var index = 0; index < found.Length; index++)
        {
            // "El jueves 14 de enero" names one day. The date decides, and the answer shows it.
            if (found[index].Groups["weekday"].Success && (Qualifies(text, found, index, index + 1) || Qualifies(text, found, index - 1, index)))
                continue;
            if (Resolve(found[index], today, otherWeek.Success ? monday : null) is not { } day) return Invalid(today, remaining);
            named.Add((found[index], day));
        }

        var relative = found.Any(match => match.Groups["relative"] is { Success: true } day && day.Value != PartOfToday);
        if (named.Count == 0)
        {
            if (weekend.Success)
            {
                var saturday = today.AddDays((5 - Offset(today.DayOfWeek) + 7) % 7);
                if (today.DayOfWeek == DayOfWeek.Sunday) saturday = today.AddDays(-1);
                if (weekend.Groups["next"].Success && saturday <= today) saturday = saturday.AddDays(7);
                if (weekend.Groups["last"].Success)
                {
                    var last = saturday.AddDays(-7);
                    return new(last, last.AddDays(1), true, false, false, remaining);
                }
                return new(saturday < today ? today : saturday, saturday.AddDays(1), true, false, false, remaining);
            }
            if (otherWeek.Success) return new(monday, monday.AddDays(6), true, false, false, remaining);
            if (ReadMonth(remaining, today) is { } month)
                return new(month.From, month.To, true, false, false, Regex.Replace(remaining, $@"\b(?:este\s+)?(?:mes(?:\s+que\s+viene)?|{Months})\b", " "));
        }
        // A day that was named and not understood is asked about. Guessing would answer for another day.
        if (Regex.IsMatch(remaining, $@"\b(?:dentro\s+de|semanas|mes|meses|pasad[oa]s?|{Months})\b|\b(?:el|al|del)\s+\d{{1,2}}\b(?!\s*[:h])")) return Invalid(today, remaining);

        var from = named.Count == 0 ? today : named.Min(item => item.Day);
        var to = named.Count == 0 ? week.Success ? today.AddDays(6) : today : named.Max(item => item.Day);
        if (named.Count > 1 && !IsRange(text, named, ref from, ref to)) return Invalid(today, remaining);

        var count = Regex.Match(remaining, @"\b(\d{1,4})\s*dias?\b");
        if (count.Success && named.Count <= 1 && named.All(item => !item.Match.Groups["iso"].Success))
        {
            var days = int.Parse(count.Groups[1].Value, CultureInfo.InvariantCulture);
            if (days is < 1 or > 31) return Invalid(today, remaining);
            to = from.AddDays(days - 1);
        }
        if (to < from || to.DayNumber - from.DayNumber > 30 || to == DateOnly.MaxValue) return Invalid(today, remaining);
        return new(from, to, named.Count > 0 || week.Success || count.Success, false, relative, remaining);
    }

    private static (DateOnly From, DateOnly To)? ReadMonth(string text, DateOnly today)
    {
        var start = new DateOnly(today.Year, today.Month, 1);
        var name = Regex.Match(text, $@"\b(?:{Months})\b");
        if (name.Success)
        {
            while (MonthNames[start.Month - 1] != name.Value.Replace("setiembre", "septiembre")) start = start.AddMonths(1);
        }
        else if (Regex.IsMatch(text, @"\bmes\s+que\s+viene\b|\bproximo\s+mes\b")) start = start.AddMonths(1);
        else if (!Regex.IsMatch(text, @"\beste\s+mes\b")) return null;
        return (start < today ? today : start, start.AddMonths(1).AddDays(-1));
    }

    private static bool IsRange(string text, List<(Match Match, DateOnly Day)> named, ref DateOnly from, ref DateOnly to)
    {
        var days = named.Select(item => item.Day).ToArray();
        if (days.Length == 2)
        {
            var end = named[0].Match.Index + named[0].Match.Length;
            var between = text[end..named[1].Match.Index];
            if (named.All(item => item.Match.Groups["iso"].Success) || Regex.IsMatch(between, @"^\s*(?:al?|hasta|-)(?:\s+el)?\s*$"))
            {
                from = days[0];
                // "Del viernes al lunes" ends on the Monday after that Friday.
                to = days[1] < days[0] && named[1].Match.Groups["weekday"].Success ? days[1].AddDays(7) : days[1];
                return true;
            }
        }
        // Separate days are read together only when nothing lies between them.
        var distinct = days.Distinct().Order().ToArray();
        return distinct[^1].DayNumber - distinct[0].DayNumber == distinct.Length - 1;
    }

    private static DateOnly? Resolve(Match match, DateOnly today, DateOnly? weekStart)
    {
        if (match.Groups["iso"].Success)
            return DateOnly.TryParseExact(match.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var iso) ? iso : null;
        if (match.Groups["ahead"].Success)
        {
            var amount = int.TryParse(match.Groups["ahead"].Value, out var digits) ? digits
                : Math.Max(1, Array.IndexOf(Numbers.Split('|'), match.Groups["ahead"].Value));
            return today.AddDays(match.Groups["unit"].Value[0] == 's' ? amount * 7 : amount);
        }
        if (match.Groups["relative"].Success)
            return match.Value[0] == 'p' ? today.AddDays(2) : match.Value.StartsWith("ant", StringComparison.Ordinal) ? today.AddDays(-2)
                : match.Value switch { "hoy" or "today" or PartOfToday => today, "ayer" or "yesterday" => today.AddDays(-1), _ => today.AddDays(1) };
        if (match.Groups["weekday"].Success)
        {
            var offset = Array.IndexOf(Weekdays.Split('|'), match.Groups["weekday"].Value);
            if (weekStart is { } start) return start.AddDays(offset);
            var ahead = (offset - Offset(today.DayOfWeek) + 7) % 7;
            if (match.Groups["last"].Success) return today.AddDays(ahead - 7);
            return today.AddDays(ahead == 0 && match.Groups["next"].Success ? 7 : ahead);
        }
        if (match.Groups["monthDay"].Success)
        {
            var wanted = Number(match.Groups["monthDay"].Value);
            for (var month = new DateOnly(today.Year, today.Month, 1); month < today.AddMonths(3); month = month.AddMonths(1))
                if (Create(month.Year, month.Month, wanted) is { } day && day >= today) return day;
            return null;
        }
        var number = Number(match.Groups["d"].Value);
        var monthNumber = match.Groups["month"].Success
            ? Array.IndexOf(MonthNames, match.Groups["month"].Value.Replace("setiembre", "septiembre")) + 1 : Number(match.Groups["m"].Value);
        if (match.Groups["y"].Success) return Create(Number(match.Groups["y"].Value), monthNumber, number);
        // Without a year it is the next time that date exists.
        for (var year = today.Year; year <= today.Year + 8; year++)
            if (Create(year, monthNumber, number) is { } day && day >= today) return day;
        return null;
    }

    private static bool Qualifies(string text, Match[] found, int left, int right)
    {
        if (left < 0 || right >= found.Length) return false;
        if (found[left].Groups["weekday"].Success && found[right].Groups["weekday"].Success) return false;
        return Regex.IsMatch(text[(found[left].Index + found[left].Length)..found[right].Index], @"^[\s,]*$");
    }

    private static DateOnly? Create(int year, int month, int day) =>
        year is > 0 and < 9999 && month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month) ? new(year, month, day) : null;
    private static int Number(string value) => value is "primero" or "uno" ? 1 : int.Parse(value, CultureInfo.InvariantCulture);
    private static int Offset(DayOfWeek day) => ((int)day + 6) % 7;
    private static TelegramQuestionPeriod Invalid(DateOnly today, string remaining) => new(today, today, true, true, false, remaining);
}
