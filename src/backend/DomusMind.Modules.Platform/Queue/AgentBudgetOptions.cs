namespace DomusMind.Modules.Platform.Queue;

/// <summary>
/// The one limit all parts of a request share (ADR-0022 decision 5). Configuration section "Agents:Budget". The docs name one
/// shared limit but no figures; these defaults are recorded as an open gap in the change issue-450-agents-coordination.
/// </summary>
internal sealed class AgentBudgetOptions
{
    public const string Section = "Agents:Budget";

    public int ModelCalls { get; set; } = 12;

    public int Tokens { get; set; } = 20000;

    public int Children { get; set; } = 2;
}
