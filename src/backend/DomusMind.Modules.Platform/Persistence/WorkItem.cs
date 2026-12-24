namespace DomusMind.Modules.Platform.Persistence;

/// <summary>
/// One row of platform.work_items (ADR-0018). Payload and outcome are JSON text and are never logged: they can hold
/// household request text. State changes go through <see cref="Queue.WorkQueue"/>, which owns the SQL.
/// </summary>
internal sealed class WorkItem
{
    public WorkItemId Id { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Agent { get; set; } = string.Empty;
    public string Payload { get; set; } = "{}";
    public string Status { get; set; } = Queue.WorkStatus.Queued;
    public string? OutcomeCode { get; set; }
    public string? Outcome { get; set; }
    public int Attempts { get; set; }
    public int MaxAttempts { get; set; }
    public DateTimeOffset DeadlineAt { get; set; }
    public int LeaseGeneration { get; set; }
    public DateTimeOffset? LeaseExpiresAt { get; set; }
    public string? ClaimedBy { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
