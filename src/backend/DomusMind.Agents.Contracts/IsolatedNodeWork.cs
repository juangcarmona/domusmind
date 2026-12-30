namespace DomusMind.Agents.Contracts;

/// <summary>Explicit evidence-only execution, never authority inherited from the reading-only profile.</summary>
public static class IsolatedNodeWork
{
    public const string Kind = "operator-isolated-diagnosis";
    public const string Tool = "diagnose_node";
}

public sealed record IsolatedNodeDiagnosisResponse(string Status, Guid? ExecutionId);
