namespace DomusMind.Modules.Operation.Domain;

/// <summary>A one-time enrolment token, kept only as a SHA-256 hash. <see cref="UsedAt"/> is a concurrency token, so two nodes cannot both use it.</summary>
internal sealed class EnrolmentToken
{
    public Guid Id { get; set; }
    public Guid NodeId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
}
