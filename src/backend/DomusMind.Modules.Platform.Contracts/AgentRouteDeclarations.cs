namespace DomusMind.Modules.Platform.Contracts;

/// <summary>
/// Endpoint metadata: the tool a work item must hold to call an agent route. Only the Platform module can create it, together with the
/// filter that enforces it, so a route cannot claim a tool that nothing checks.
/// </summary>
public sealed class AgentToolRequirement
{
    internal AgentToolRequirement(string tool) => Tool = tool;

    public string Tool { get; }
}

/// <summary>Endpoint metadata: why an agent route needs no tool, for the routes that run the work item itself.</summary>
public sealed class AgentToolExemption
{
    internal AgentToolExemption(string reason) => Reason = reason;

    public string Reason { get; }
}
