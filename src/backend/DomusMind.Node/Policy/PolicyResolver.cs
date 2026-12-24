using DomusMind.Node.Protocol;

namespace DomusMind.Node.Policy;

/// <summary>Finds the policy entry that allowed a request, so run arguments come from the policy.</summary>
public static class PolicyResolver
{
    public static PolicyEntry? Resolve(NodeRequest request, NodePolicy? policy) => throw new NotImplementedException();
}
