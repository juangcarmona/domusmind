namespace DomusMind.Node.Readers;

/// <summary>Explicit parsers for the /proc text formats. A malformed text gives null, never a guess.</summary>
public static class ProcParsers
{
    public static Dictionary<string, string>? ParseUptime(string text) => throw new NotImplementedException();

    public static Dictionary<string, string>? ParseLoad(string text) => throw new NotImplementedException();

    public static Dictionary<string, string>? ParseMemory(string text) => throw new NotImplementedException();
}
