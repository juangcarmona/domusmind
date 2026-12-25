namespace DomusMind.Modules.Platform.Triggers;

/// <summary>Timing of the trigger scheduler. Configuration section "Platform:Triggers"; the defaults are the production values.</summary>
internal sealed class TriggerOptions
{
    public const string Section = "Platform:Triggers";

    /// <summary>How often the scheduler looks for due slots and unfinished occurrences.</summary>
    public TimeSpan TickInterval { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>An occurrence not started within this time after its slot never runs late. 30 minutes is the only figure the product model gives for scheduled work (BR-TELEGRAM-JOB-POLICY).</summary>
    public TimeSpan StartWindow { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>Time an agent run of one occurrence has before the queue expires it.</summary>
    public TimeSpan RunDeadline { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>A publication claimed this long ago with no recorded outcome is uncertain: the process may have died after sending.</summary>
    public TimeSpan ClaimTimeout { get; set; } = TimeSpan.FromMinutes(2);

    public int RunMaxAttempts { get; set; } = 2;

    /// <summary>Most occurrences a preview shows.</summary>
    public int PreviewLimit { get; set; } = 14;
}
