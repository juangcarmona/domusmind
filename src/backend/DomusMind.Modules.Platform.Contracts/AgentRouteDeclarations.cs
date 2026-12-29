namespace DomusMind.Modules.Platform.Contracts;

/// <summary>
/// Endpoint metadata: the tool a work item must hold to call an agent route. Use the same requirement to check access and declare the tool.
/// </summary>
public sealed class AgentToolRequirement
{
    internal AgentToolRequirement(string tool) => Tool = tool;

    public string Tool { get; }

    internal bool Allows(AgentPrincipal principal) => principal.MayUse(Tool);
}

/// <summary>Endpoint metadata: why an agent route needs no tool, for the routes that run the work item itself.</summary>
public sealed class AgentToolExemption
{
    internal AgentToolExemption(string reason) => Reason = reason;

    public string Reason { get; }
}
