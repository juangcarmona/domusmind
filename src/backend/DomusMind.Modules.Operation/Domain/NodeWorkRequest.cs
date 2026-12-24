namespace DomusMind.Modules.Operation.Domain;

/// <summary>A request waiting for, claimed by or finished on a node. The lease follows the same semantics as the platform queue (ADR-0018).</summary>
internal sealed class NodeWorkRequest
{
    public Guid Id { get; set; }
    public Guid NodeId { get; set; }
    public string CapabilityId { get; set; } = string.Empty;
    public string ParametersJson { get; set; } = "{}";
    public string RequestedBy { get; set; } = string.Empty;
    public Guid? ConfirmationId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public RequestState State { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ClaimedAt { get; set; }
    public DateTimeOffset? LeaseUntil { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>The node's result status (Succeeded, Refused, Failed, Unknown) or why the core ended the request.</summary>
    public string? Outcome { get; set; }
}
