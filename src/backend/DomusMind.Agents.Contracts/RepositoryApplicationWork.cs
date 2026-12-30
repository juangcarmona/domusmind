namespace DomusMind.Agents.Contracts;

/// <summary>One fixed confirmed artifact application. This root never has model authority.</summary>
public static class RepositoryApplicationWork
{
    public const string Kind = "operator-artifact-application";
    public const string Tool = "apply_artifact";
}
public sealed record RepositoryApplicationProgress(string Status, Guid? ExecutionId);
