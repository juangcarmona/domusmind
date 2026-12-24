using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Reporting;

namespace DomusMind.Node.Actions;

/// <summary>
/// Runs the one catalogue action (BR-MACHINE-CHANGES). The unit comes from the policy entry, never from the request.
/// The key is recorded before the restart; a repeated key never runs again; an outcome that cannot be confirmed is
/// reported as Unknown and is not retried.
/// </summary>
public sealed class ActionRunner(IUnitControl units, IIdempotencyStore store, ResultReporter reporter)
{
    private const string Reader = NodeCatalogue.RestartService;

    public async Task<NodeResult> RunAsync(NodeRequest request, PolicyState policy, CancellationToken cancellationToken)
    {
        var stored = store.Get(request.IdempotencyKey);
        if (stored is not null)
        {
            return stored.Result
                ?? reporter.Report(request, policy.Info, NodeResultStatus.Unknown, "interrupted", [], Reader);
        }

        var decision = PolicyGuard.Evaluate(request, policy.Policy);
        var entry = PolicyResolver.Resolve(request, policy.Policy);
        if (!decision.Allowed || entry is null)
        {
            var reason = RefusalReasonCodes.Code(decision.Reason ?? RefusalReason.NotListed);
            return reporter.Report(request, policy.Info, NodeResultStatus.Refused, reason, [], Reader);
        }

        var unit = entry.Arguments![NodeCatalogue.UnitArgument];
        if (!SystemctlCommand.IsValidUnit(unit))
        {
            return reporter.Report(request, policy.Info, NodeResultStatus.Refused, RefusalReasonCodes.InvalidUnit, [], Reader);
        }

        store.Begin(request.IdempotencyKey);
        var result = await RestartAsync(request, policy.Info, unit, cancellationToken);
        store.Complete(request.IdempotencyKey, result);
        return result;
    }

    private async Task<NodeResult> RestartAsync(NodeRequest request, PolicyInfo info, string unit, CancellationToken cancellationToken)
    {
        bool restarted;
        try
        {
            restarted = await units.RestartAsync(unit, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return reporter.Report(request, info, NodeResultStatus.Unknown, "outcome_unknown", [], Reader, ex.GetType().Name);
        }

        if (!restarted)
        {
            return reporter.Report(request, info, NodeResultStatus.Failed, "restart_failed", [], Reader);
        }

        UnitState? state = null;
        try
        {
            state = await units.GetStateAsync(unit, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return reporter.Report(request, info, NodeResultStatus.Unknown, "state_unconfirmed", [], Reader, ex.GetType().Name);
        }

        if (state is null)
        {
            return reporter.Report(request, info, NodeResultStatus.Unknown, "state_unconfirmed", [], Reader);
        }

        var values = new Dictionary<string, string> { ["load"] = state.Load, ["active"] = state.Active, ["sub"] = state.Sub };
        return state.Active == "active"
            ? reporter.Report(request, info, NodeResultStatus.Succeeded, null, values, Reader)
            : reporter.Report(request, info, NodeResultStatus.Failed, "not_active_after_restart", values, Reader);
    }
}
