namespace DomusMind.Agents.Host.Persistence;

/// <summary>
/// One run of an agent on one claim of a work item. It records that a run happened and how it ended, never what was
/// asked or answered (BR-HOUSEHOLD-CONTENT-PROCESSING): no request text, no answer, no token.
/// </summary>
internal sealed class AgentRun
{
    public Guid ItemId { get; set; }
    public int Generation { get; set; }
    public string Agent { get; set; } = string.Empty;
    public string Status { get; set; } = RunStatuses.Running;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public string Model { get; set; } = string.Empty;
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
}

internal static class RunStatuses
{
    public const string Running = "running";
    public const string Completed = "completed";
    public const string Failed = "failed";
    public const string LeaseLost = "lease_lost";
    public const string Cancelled = "cancelled";
}
