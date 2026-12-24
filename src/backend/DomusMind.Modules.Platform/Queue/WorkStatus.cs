namespace DomusMind.Modules.Platform.Queue;

/// <summary>Status values of platform.work_items (ADR-0018). A string column with a check constraint.</summary>
internal static class WorkStatus
{
    public const string Queued = "queued";
    public const string Claimed = "claimed";
    public const string Completed = "completed";
    public const string Failed = "failed";
    public const string Expired = "expired";
    public const string Cancelled = "cancelled";
}

/// <summary>Outcome codes the queue itself writes. Callers add their own (for example model_unavailable).</summary>
internal static class WorkOutcomeCodes
{
    public const string LeaseLost = "lease_lost";
    public const string AgentsUnavailable = "agents_unavailable";
}
