using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Core;
using Microsoft.Extensions.AI;

namespace DomusMind.Agents.Host.Running;

/// <summary>What the tools of one run tell the runner: the core refused the claim, so the run must stop and report nothing.</summary>
internal sealed class RunState(CancellationTokenSource run)
{
    public bool LeaseGone { get; private set; }

    public CancellationToken Token => run.Token;

    public void MarkLeaseGone()
    {
        LeaseGone = true;
        run.Cancel();
    }
}

internal static class ToolSet
{
    public static IReadOnlyList<AIFunction> Build(ClaimWorkResponse claim, CoreClient core, AgentsHostOptions options, RunState state) =>
        throw new NotImplementedException();
}
