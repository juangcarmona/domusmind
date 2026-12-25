using System.Globalization;
using DomusMind.Node.Actions;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Reporting;

namespace DomusMind.Node.Readers;

/// <summary>Runs the catalogue readings. Arguments come from the matching policy entry, never from the request.</summary>
public sealed class ReadingRunner(IHostProbe probe, IUnitControl units, ResultReporter reporter)
{
    private const string SourceUnreadable = "source_unreadable";

    public async Task<NodeResult> ReadAsync(NodeRequest request, PolicyState policy, CancellationToken cancellationToken)
    {
        var reader = ResultReporter.KnownCapability(request);
        var decision = PolicyGuard.Evaluate(request, policy.Policy);
        var entry = PolicyResolver.Resolve(request, policy.Policy);
        if (!decision.Allowed || entry is null)
        {
            var reason = RefusalReasonCodes.Code(decision.Reason ?? RefusalReason.NotListed);
            return reporter.Report(request, policy.Info, NodeResultStatus.Refused, reason, [], reader);
        }

        try
        {
            var values = await ObserveAsync(request.CapabilityId, entry.Arguments ?? [], cancellationToken);
            return values is null
                ? reporter.Report(request, policy.Info, NodeResultStatus.Failed, SourceUnreadable, [], reader)
                : reporter.Report(request, policy.Info, NodeResultStatus.Succeeded, null, values, reader);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return reporter.Report(request, policy.Info, NodeResultStatus.Failed, SourceUnreadable, [], reader, ex.GetType().Name);
        }
    }

    private async Task<Dictionary<string, string>?> ObserveAsync(string capabilityId, Dictionary<string, string> arguments, CancellationToken cancellationToken)
    {
        switch (capabilityId)
        {
            case NodeCatalogue.Uptime:
                return Parse(probe.ReadUptime(), ProcParsers.ParseUptime);
            case NodeCatalogue.Load:
                return Parse(probe.ReadLoadAverage(), ProcParsers.ParseLoad);
            case NodeCatalogue.Memory:
                return Parse(probe.ReadMemoryInfo(), ProcParsers.ParseMemory);
            case NodeCatalogue.Disk:
                var disk = probe.ReadDisk(arguments[NodeCatalogue.MountArgument]);
                return disk is null
                    ? null
                    : new()
                    {
                        ["totalBytes"] = disk.TotalBytes.ToString(CultureInfo.InvariantCulture),
                        ["freeBytes"] = disk.FreeBytes.ToString(CultureInfo.InvariantCulture)
                    };
            case NodeCatalogue.ServiceState:
                var state = await units.GetStateAsync(arguments[NodeCatalogue.UnitArgument], cancellationToken);
                return state is null ? null : new() { ["load"] = state.Load, ["active"] = state.Active, ["sub"] = state.Sub };
            default:
                return null;
        }
    }

    private static Dictionary<string, string>? Parse(string? text, Func<string, Dictionary<string, string>?> parser) =>
        text is null ? null : parser(text);
}
