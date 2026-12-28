namespace DomusMind.Modules.Platform.Persistence;

/// <summary>
/// One row of platform.work_contributions: which agent did which part of a request. It holds a label, never the question or
/// the answer; the status is read from the child item.
/// </summary>
internal sealed class WorkContribution
{
    public Guid Id { get; set; }
    public WorkItemId RootId { get; set; }
    public WorkItemId ChildId { get; set; }
    /// <summary>1-based position among the parts of the request; it orders them.</summary>
    public int Ordinal { get; set; }
    public string Agent { get; set; } = string.Empty;
    public string Part { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
