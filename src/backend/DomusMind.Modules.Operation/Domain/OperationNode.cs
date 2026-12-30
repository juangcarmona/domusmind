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
    public string? ExecutionProfile { get; set; }
    public string? ExecutionEngineVersion { get; set; }
    public string? ExecutionEngineSha256 { get; set; }
    public string? ExecutionPolicyHash { get; set; }
    public DateTimeOffset? ExecutionSeenAt { get; set; }
    public bool ExecutionReady { get; set; }
    public string? RepositoryWorkspaceJson { get; set; }
    public string? RepositoryPolicyHash { get; set; }
    public string? RepositoryRuntimeHash { get; set; }
    public DateTimeOffset? RepositorySeenAt { get; set; }
    public bool RepositoryReady { get; set; }
    public string? ApplicationTargetJson { get; set; }
    public string? ApplicationPolicyHash { get; set; }
    public DateTimeOffset? ApplicationSeenAt { get; set; }
    public bool ApplicationReady { get; set; }
}
