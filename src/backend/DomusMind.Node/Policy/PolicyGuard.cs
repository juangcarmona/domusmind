using DomusMind.Node.Protocol;

namespace DomusMind.Node.Policy;

public enum RefusalReason
{
    PolicyUnavailable,
    UnknownCapability,
    NotListed,
    ExtraArgument,
    ArgumentMismatch
}

/// <summary>Allow, or refuse with a closed reason code.</summary>
public readonly record struct GuardDecision(bool Allowed, RefusalReason? Reason)
{
    public static GuardDecision Allow { get; } = new(true, null);

    public static GuardDecision Refuse(RefusalReason reason) => new(false, reason);
}

/// <summary>The decision, as a pure function of a request and the loaded policy (ADR-0019).</summary>
public static class PolicyGuard
{
    public static GuardDecision Evaluate(NodeRequest request, NodePolicy? policy) =>
        throw new NotImplementedException();

    private static List<PolicyEntry>? Entries(string capabilityId, NodePolicy policy)
    {
        if (NodeCatalogue.IsReading(capabilityId))
        {
            return policy.Readings;
        }

        return NodeCatalogue.IsAction(capabilityId) ? policy.Actions : null;
    }

    private static bool Matches(PolicyEntry entry, Dictionary<string, string> requested)
    {
        var listed = entry.Arguments ?? [];
        return listed.Count == requested.Count
            && listed.All(p => requested.TryGetValue(p.Key, out var value) && string.Equals(value, p.Value, StringComparison.Ordinal));
    }
}
