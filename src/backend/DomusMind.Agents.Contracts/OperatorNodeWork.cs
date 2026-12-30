namespace DomusMind.Agents.Contracts;

/// <summary>Operator-owned read-only work, never admitted through the household or ordinary personal-agent paths.</summary>
public static class OperatorNodeWork
{
    public const string Kind = "operator-node-request";
    public const string Agent = "suricata";
    public const string ReadTool = "read_node";
    public static IReadOnlyList<string> Readings { get; } = ["memory", "load", "uptime"];
}

public sealed record NodeDiagnosisReading(string Capability, string Status, string? Reason,
    IReadOnlyDictionary<string, string> Values, string? Source, DateTimeOffset? ObservedAt, long? AgeSeconds);

public sealed record NodeDiagnosisResponse(string Status, string? Node, IReadOnlyList<NodeDiagnosisReading> Readings);
