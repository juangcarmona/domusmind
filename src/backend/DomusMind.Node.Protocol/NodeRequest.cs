namespace DomusMind.Node.Protocol;

/// <summary>A unit of work the core hands to a node. The node never accepts commands, paths or arguments outside its policy.</summary>
public sealed record NodeRequest(
    string RequestId,
    string IdempotencyKey,
    string CapabilityId,
    Dictionary<string, string> Arguments);
