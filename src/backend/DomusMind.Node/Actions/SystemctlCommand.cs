using System.Diagnostics;

namespace DomusMind.Node.Actions;

/// <summary>Builds the fixed systemctl invocations. No shell, no string concatenation, unit names validated.</summary>
public static class SystemctlCommand
{
    private const int MaxUnitLength = 256;
    private const string Suffix = ".service";

    /// <summary>A plain service name: starts with a letter or digit, then letters, digits and : _ . @ -, ending in .service.</summary>
    public static bool IsValidUnit(string unit) =>
        !string.IsNullOrEmpty(unit)
        && unit.Length <= MaxUnitLength
        && unit.EndsWith(Suffix, StringComparison.Ordinal)
        && char.IsAsciiLetterOrDigit(unit[0])
        && unit.All(c => char.IsAsciiLetterOrDigit(c) || c is ':' or '_' or '.' or '@' or '-');

    public static string[] Restart(string unit) => ["restart", "--", Checked(unit)];

    public static string[] Start(string unit) => ["start", "--", Checked(unit)];

    public static string[] Show(string unit) => ["show", "--property=LoadState,ActiveState,SubState", "--", Checked(unit)];

    public static ProcessStartInfo StartInfo(string executable, string[] arguments)
    {
        var info = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            CreateNoWindow = true
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        return info;
    }

    public static UnitState? ParseState(string output)
    {
        string? load = null, active = null, sub = null;
        foreach (var line in output.Split('\n'))
        {
            var eq = line.IndexOf('=');
            if (eq <= 0)
            {
                continue;
            }

            var value = line[(eq + 1)..].Trim();
            switch (line[..eq])
            {
                case "LoadState": load = value; break;
                case "ActiveState": active = value; break;
                case "SubState": sub = value; break;
            }
        }

        return load is null || active is null || sub is null ? null : new UnitState(load, active, sub);
    }

    private static string Checked(string unit) =>
        IsValidUnit(unit) ? unit : throw new ArgumentException("Not a plain service unit name.", nameof(unit));
}
