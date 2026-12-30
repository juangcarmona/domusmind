namespace DomusMind.Modules.Operation.Domain;

/// <summary>What the operator did with a node: registered it, a certificate was bound, or it was switched off.</summary>
internal enum NodeState
{
    Configured,
    Enabled,
    Disabled
}

internal enum CapabilityKind
{
    Reading,
    Action,
    Execution
}

internal enum GrantState
{
    Granted,
    Revoked
}

internal enum RequestState
{
    Queued,
    Claimed,
    Completed,
    Expired,
    Cancelled
}

/// <summary>How much a node's state can be trusted now (FR-NODE-OBSERVATIONS).</summary>
internal enum FreshnessLabel
{
    Unknown,
    Configured,
    LastSeen,
    Observed
}
