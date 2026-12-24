using System.Diagnostics;

namespace DomusMind.Node.Actions;

/// <summary>Builds the fixed systemctl invocations. No shell, no string concatenation, unit names validated.</summary>
public static class SystemctlCommand
{
    public static bool IsValidUnit(string unit) => throw new NotImplementedException();

    public static string[] Restart(string unit) => throw new NotImplementedException();

    public static string[] Show(string unit) => throw new NotImplementedException();

    public static ProcessStartInfo StartInfo(string executable, string[] arguments) => throw new NotImplementedException();

    public static UnitState? ParseState(string output) => throw new NotImplementedException();
}
