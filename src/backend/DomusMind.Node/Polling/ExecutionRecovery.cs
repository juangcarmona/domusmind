using System.Runtime.Versioning;
using DomusMind.Node.Identity;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Polling;

[SupportedOSPlatform("linux")]
internal static class ExecutionRecovery
{
    internal static async Task ConfirmAsync(NodeExecutionConfiguration config, ExecutionCoreClient core, Guid id, long generation,
        bool reportToCore, CancellationToken ct, string profile = NodeExecutionProtocol.Profile)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct);
        bound.CancelAfter(TimeSpan.FromSeconds(25));
        await using var launcher = await NodeLauncherConnection.ConnectAsync(config, bound.Token, profile);
        await launcher.SendAsync(new(NodeExecutionProtocol.Version, "recover", id, generation, profile), bound.Token);
        var response = await launcher.ReadAsync(bound.Token);
        if (response.Kind != "recovered" || response.ExecutionId != id || response.Generation != generation
            || response.ProcessStopped != true) throw new IOException("Runtime stop remains unconfirmed.");
        if (reportToCore) await core.StoppedAsync(id, generation, bound.Token);
    }
}
