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

    /// <summary>The item this one was delegated from, or null for a request (ADR-0022 decision 5).</summary>
    public Guid? ParentId { get; set; }

    /// <summary>The request all parts belong to; the item itself for a request. Budget, cancellation and routing live there.</summary>
    public Guid RootId { get; set; }

    /// <summary>0 for a request, 1 for a delegated part. Delegation stops at 1.</summary>
    public int Depth { get; set; }

    /// <summary>The household member the request acts for. Children inherit it; no host input sets it.</summary>
    public Guid? Requester { get; set; }

    /// <summary>"local_only" or "hosted_allowed", decided before the first model call (ADR-0028). Children inherit it.</summary>
    public string Routing { get; set; } = WorkRouting.LocalOnly;

    /// <summary>True once document content entered the request or one of its parts.</summary>
    public bool DocumentDerived { get; set; }

    public Guid[]? ListEvidence { get; set; } = [];

    public string DocumentEvidence { get; set; } = "[]";

    /// <summary>Set on every item of a request when the member cancels it.</summary>
    public DateTimeOffset? CancelledAt { get; set; }
}
