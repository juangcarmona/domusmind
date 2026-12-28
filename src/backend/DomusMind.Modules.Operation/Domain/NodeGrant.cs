namespace DomusMind.Modules.Operation.Domain;

/// <summary>
/// The operator's review of one capability for one node. It is usable only while it is granted and the reviewed
/// definition is still the current one (BR-CONFIGURED-IS-NOT-AUTHORIZED).
/// </summary>
internal sealed class NodeGrant
{
    public Guid Id { get; set; }
    public Guid NodeId { get; set; }
    public string CapabilityId { get; set; } = string.Empty;
    public string ReviewedDefinitionHash { get; set; } = string.Empty;
    public string ReviewedBy { get; set; } = string.Empty;
    public DateTimeOffset ReviewedAt { get; set; }
    public GrantState State { get; set; }

    public bool IsUsableFor(Capability capability) =>
        State == GrantState.Granted
        && string.Equals(ReviewedDefinitionHash, capability.DefinitionHash, StringComparison.Ordinal);
}
