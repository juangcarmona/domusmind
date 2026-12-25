namespace DomusMind.Modules.Platform.Persistence;

/// <summary>
/// One row of platform.work_budgets: the single limit all parts of a request share (ADR-0022 decision 5). The counters change
/// only through <see cref="Queue.WorkQueue"/>, one conditional UPDATE per spend, so concurrent parts cannot overspend.
/// </summary>
internal sealed class WorkBudget
{
    public WorkItemId RootId { get; set; }
    public int ModelCallsLimit { get; set; }
    public int ModelCallsUsed { get; set; }
    public int TokensLimit { get; set; }
    public int TokensUsed { get; set; }
    public int ChildrenLimit { get; set; }
    public int ChildrenUsed { get; set; }
}
