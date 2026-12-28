namespace DomusMind.Modules.Platform.Queue;

/// <summary>Timing of the queue. Configuration section "Platform:Queue"; the defaults are the production values.</summary>
internal sealed class WorkQueueOptions
{
    public const string Section = "Platform:Queue";

    /// <summary>How long a claim or a heartbeat keeps the lease.</summary>
    public TimeSpan LeaseDuration { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>How often the reaper runs.</summary>
    public TimeSpan ReaperInterval { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Polling fallback inside a long poll, so a lost notification cannot stall work.</summary>
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Longest wait a long poll accepts.</summary>
    public TimeSpan MaxWait { get; set; } = TimeSpan.FromSeconds(25);

    /// <summary>First and longest pause before the LISTEN connection is reopened.</summary>
    public TimeSpan ListenerRetryMin { get; set; } = TimeSpan.FromMilliseconds(200);
    public TimeSpan ListenerRetryMax { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Time a household request has to be answered before it expires as agents_unavailable.</summary>
    public TimeSpan RequestDeadline { get; set; } = TimeSpan.FromSeconds(90);

    /// <summary>Claims a household request gets before a retryable failure becomes final.</summary>
    public int RequestMaxAttempts { get; set; } = 2;

    /// <summary>Time a skill proposal or decision has to be applied by the agents host before it expires.</summary>
    public TimeSpan SkillWorkDeadline { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>Claims a skill proposal or decision gets before a retryable failure becomes final.</summary>
    public int SkillWorkMaxAttempts { get; set; } = 3;
}
