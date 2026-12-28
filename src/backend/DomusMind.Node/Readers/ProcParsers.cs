using System.Globalization;

namespace DomusMind.Node.Readers;

/// <summary>Explicit parsers for the /proc text formats. A malformed text gives null, never a guess.</summary>
public static class ProcParsers
{
    private const NumberStyles Plain = NumberStyles.AllowDecimalPoint;

    public static Dictionary<string, string>? ParseUptime(string text)
    {
        var fields = Fields(text);
        return fields.Length >= 1 && IsNonNegative(fields[0])
            ? new() { ["uptimeSeconds"] = fields[0] }
            : null;
    }

    public static Dictionary<string, string>? ParseLoad(string text)
    {
        var fields = Fields(text);
        return fields.Length >= 3 && fields.Take(3).All(IsNonNegative)
            ? new() { ["load1"] = fields[0], ["load5"] = fields[1], ["load15"] = fields[2] }
            : null;
    }

    public static Dictionary<string, string>? ParseMemory(string text)
    {
        var total = Kilobytes(text, "MemTotal:");
        var available = Kilobytes(text, "MemAvailable:");
        return total is null || available is null
            ? null
            : new()
            {
                ["totalBytes"] = (total.Value * 1024).ToString(CultureInfo.InvariantCulture),
                ["availableBytes"] = (available.Value * 1024).ToString(CultureInfo.InvariantCulture)
            };
    }

    private static string[] Fields(string text) =>
        text.Split(['\n'], 2)[0].Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);

    private static bool IsNonNegative(string field) =>
        double.TryParse(field, Plain, CultureInfo.InvariantCulture, out var value) && value >= 0;

    private static long? Kilobytes(string text, string label)
    {
        foreach (var line in text.Split('\n'))
        {
            if (!line.StartsWith(label, StringComparison.Ordinal))
            {
                continue;
            }

            var fields = line[label.Length..].Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            return fields.Length >= 1 && long.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out var kb) ? kb : null;
        }

        return null;
    }
}
