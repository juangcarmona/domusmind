namespace DomusMind.Modules.Operation.Domain;

/// <summary>The operator's confirmation of one exact change. One confirmation authorizes one request (BR-MACHINE-CHANGES).</summary>
internal sealed class ChangeConfirmation
{
    public Guid Id { get; set; }
    public Guid NodeId { get; set; }
    public string CapabilityId { get; set; } = string.Empty;
    public string ChangeText { get; set; } = string.Empty;
    public string ConfirmedBy { get; set; } = string.Empty;
    public DateTimeOffset ConfirmedAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
}
