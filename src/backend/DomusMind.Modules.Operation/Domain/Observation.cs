namespace DomusMind.Modules.Operation.Domain;

/// <summary>What a node reported for one request, with its source and both clocks.</summary>
internal sealed class Observation
{
    public Guid Id { get; set; }
    public Guid NodeId { get; set; }
    public string CapabilityId { get; set; } = string.Empty;
    public Guid RequestId { get; set; }
    public string ValueJson { get; set; } = "{}";
    public string Source { get; set; } = string.Empty;
    public DateTimeOffset ObservedAt { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ReasonCode { get; set; }
    public string PolicyVersion { get; set; } = string.Empty;
    public string PolicyHash { get; set; } = string.Empty;
}
