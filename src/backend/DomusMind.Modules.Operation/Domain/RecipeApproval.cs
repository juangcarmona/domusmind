namespace DomusMind.Modules.Operation.Domain;

/// <summary>
/// The operator's approval of one version of a recipe on one machine, with its schedule (BR-MAINTENANCE-RECIPES). The digest
/// is the version: another digest is another recipe. An approval that ended never comes back; a stopped one waits for the operator.
/// </summary>
internal sealed class RecipeApproval
{
    public Guid Id { get; set; }
    public Guid NodeId { get; set; }
    public string Folder { get; set; } = string.Empty;
    public string Recipe { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Digest { get; set; } = string.Empty;
    public int MaximumChanges { get; set; }

    /// <summary>The local time of the daily run, or null when it runs only when the operator asks.</summary>
    public TimeOnly? RunAt { get; set; }
    public string? TimeZoneId { get; set; }
    public DateTimeOffset? NextRunAt { get; set; }
    public Guid ApprovedBy { get; set; }
    public Guid? FamilyId { get; set; }
    public DateTimeOffset ApprovedAt { get; set; }

    /// <summary>When an adult stopped all agents. Only the operator starts it again.</summary>
    public DateTimeOffset? StoppedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }

    public bool MayRun => EndedAt is null && StoppedAt is null;

    public void Schedule(DateTimeOffset now)
    {
        NextRunAt = RunAt is { } time && MayRun && TimeZoneId is not null
            ? new DateTimeOffset(DomusMind.Modules.Family.Contracts.LocalTime.Next(now.UtcDateTime, time, TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId)), TimeSpan.Zero)
            : null;
    }
}
