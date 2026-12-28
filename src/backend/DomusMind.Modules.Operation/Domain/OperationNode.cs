namespace DomusMind.Modules.Operation.Domain;

/// <summary>A machine as the core knows it: a node name and a certificate fingerprint. No address, no inventory.</summary>
internal sealed class OperationNode
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public NodeState State { get; set; }
    public string? CertificateFingerprint { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? EnrolledAt { get; set; }
    public DateTimeOffset? LastSeenAt { get; set; }
}
