using DomusMind.Node.Protocol;

namespace DomusMind.Node.Policy;

/// <summary>Finds the policy entry that allowed a request, so run arguments come from the policy and not from the request.</summary>
public static class PolicyResolver
{
    public static PolicyEntry? Resolve(NodeRequest request, NodePolicy? policy)
    {
        if (policy is null)
        {
            return null;
        }

        var entries = NodeCatalogue.IsReading(request.CapabilityId) ? policy.Readings
            : NodeCatalogue.IsAction(request.CapabilityId) ? policy.Actions
            : null;
        var requested = request.Arguments ?? [];
        return entries?.FirstOrDefault(e => string.Equals(e.Id, request.CapabilityId, StringComparison.Ordinal) && PolicyGuard.Matches(e, requested));
    }
}
