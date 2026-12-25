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
    public static GuardDecision Evaluate(NodeRequest request, NodePolicy? policy)
    {
        if (policy is null)
        {
            return GuardDecision.Refuse(RefusalReason.PolicyUnavailable);
        }

        var entries = Entries(request.CapabilityId, policy);
        if (entries is null)
        {
            return GuardDecision.Refuse(RefusalReason.UnknownCapability);
        }

        var candidates = entries.Where(e => string.Equals(e.Id, request.CapabilityId, StringComparison.Ordinal)).ToArray();
        if (candidates.Length == 0)
        {
            return GuardDecision.Refuse(RefusalReason.NotListed);
        }

        var requested = request.Arguments ?? [];
        var allowedNames = NodeCatalogue.ArgumentNames(request.CapabilityId);
        if (requested.Keys.Any(k => !allowedNames.Contains(k, StringComparer.Ordinal)))
        {
            return GuardDecision.Refuse(RefusalReason.ExtraArgument);
        }

        // Every argument must equal a listed value of one entry; the request supplies nothing the policy did not list.
        return candidates.Any(c => Matches(c, requested))
            ? GuardDecision.Allow
            : GuardDecision.Refuse(RefusalReason.ArgumentMismatch);
    }

    private static List<PolicyEntry>? Entries(string capabilityId, NodePolicy policy)
    {
        if (NodeCatalogue.IsReading(capabilityId))
        {
            return policy.Readings;
        }

        return NodeCatalogue.IsAction(capabilityId) ? policy.Actions : null;
    }

    internal static bool Matches(PolicyEntry entry, Dictionary<string, string> requested)
    {
        var listed = entry.Arguments ?? [];
        return listed.Count == requested.Count
            && listed.All(p => requested.TryGetValue(p.Key, out var value) && string.Equals(value, p.Value, StringComparison.Ordinal));
    }
}
