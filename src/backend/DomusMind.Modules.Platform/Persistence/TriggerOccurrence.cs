namespace DomusMind.Modules.Platform.Persistence;

/// <summary>
/// One time a trigger fired, scheduled, manual or a retry, with its own result and, apart from it, its delivery
/// (TERM-WORK-TRIGGER). <see cref="Key"/> is unique per trigger, so the same slot cannot become two occurrences whatever
/// process, restart or owner creates it. Draft text is household content and is never logged.
/// </summary>
internal sealed class TriggerOccurrence
{
    public OccurrenceId Id { get; set; }
    public TriggerId TriggerId { get; set; }
    public Guid HouseholdId { get; set; }
    public string Origin { get; set; } = OccurrenceOrigins.Scheduled;
    public string Key { get; set; } = string.Empty;
    public DateOnly? LocalDate { get; set; }
    public DateTimeOffset DueAt { get; set; }
    public string Status { get; set; } = OccurrenceStatuses.Pending;
    public string? Result { get; set; }
    public string? Cause { get; set; }

    /// <summary>The one owner this occurrence was created under; a later transfer does not change it.</summary>
    public Guid OwnerId { get; set; }
    public long DefinitionRevision { get; set; }
    public Guid? RequestedBy { get; set; }
    public Guid? RetryOf { get; set; }
    public bool SourceGranted { get; set; }
    public bool ExecutionGranted { get; set; }
    public bool PublicationGranted { get; set; }
    public Guid? WorkItemId { get; set; }
    public string? SourceVersion { get; set; }
    public string? Draft { get; set; }
    public string Delivery { get; set; } = OccurrenceDeliveries.None;
    public string? DeliveryCause { get; set; }
    public long Revision { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? MissedNoticeHandledAt { get; set; }

    public bool IsActive => Status is OccurrenceStatuses.Pending or OccurrenceStatuses.Running;
}

internal static class OccurrenceOrigins
{
    public const string Scheduled = "scheduled";
    public const string Manual = "manual";
    public const string Retry = "retry";
}

internal static class OccurrenceStatuses
{
    public const string Pending = "pending";
    public const string Running = "running";
    public const string Completed = "completed";
    public const string DidNotRun = "did_not_run";
    public const string Skipped = "skipped";
}

/// <summary>"Nothing new", "source unavailable" and "not allowed" are different results (BR-TRIGGER-IS-NOT-PUBLICATION).</summary>
internal static class OccurrenceResults
{
    public const string Summarised = "summarised";
    public const string NothingNew = "nothing_new";
    public const string SourceUnavailable = "source_unavailable";
    public const string NotAllowed = "not_allowed";
}

internal static class OccurrenceCauses
{
    public const string StartWindowPassed = "start_window_passed";
    public const string Overlap = "overlap";
    public const string NonexistentLocalTime = "nonexistent_local_time";
    public const string TriggerChanged = "trigger_changed";
    public const string NotEnabled = "not_enabled";
    public const string AgentStopped = "agent_stopped";
    public const string SourceNotGranted = "source_not_granted";
    public const string ExecutionNotGranted = "execution_not_granted";
    public const string OwnerNotInHousehold = "owner_not_in_household";
    public const string GrantRevoked = "grant_revoked";
}

internal static class OccurrenceDeliveries
{
    public const string None = "none";
    public const string Claimed = "claimed";
    public const string Delivered = "delivered";
    public const string Failed = "failed";
    public const string Uncertain = "uncertain";
}
