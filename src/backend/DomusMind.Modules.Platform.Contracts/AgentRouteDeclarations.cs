namespace DomusMind.Modules.Platform.Contracts;

/// <summary>Endpoint metadata: the tool a work item must hold to call an agent route. Added by the filter that enforces it.</summary>
public sealed record AgentToolRequirement(string Tool);

/// <summary>Endpoint metadata: why an agent route needs no tool, for the routes that run the work item itself.</summary>
public sealed record AgentToolExemption(string Reason);
