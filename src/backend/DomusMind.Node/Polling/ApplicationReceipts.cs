using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Identity;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Polling;

[SupportedOSPlatform("linux")]
internal static class ApplicationReceipts
{
    internal static async Task RetainAsync(NodeConfig config, RepositoryApplicationReceipt receipt, CancellationToken ct)
    {
        if (!RepositoryApplicationRules.Receipt(receipt)) throw new IOException("Application receipt is invalid.");
        var root = Path.Combine(config.StateDirectory, "application-receipts"); ExecutionDirectory.EnsurePrivate(root);
        var path = Path.Combine(root, receipt.ExecutionId.ToString("N") + ".json");
        var bytes = JsonSerializer.SerializeToUtf8Bytes(receipt, RepositoryApplicationJson.Default.RepositoryApplicationReceipt);
        if (bytes.Length > 16384) throw new IOException("Application receipt exceeds its bound.");
        if (File.Exists(path))
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0 || new FileInfo(path).Length > 16384
                || !File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes)) throw new IOException("Immutable application receipt differs.");
            return;
        }
        var pending = Path.Combine(root, receipt.ExecutionId.ToString("N") + ".pending");
        await using (var file = new FileStream(pending, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write,
            Share = FileShare.None, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite }))
        { await file.WriteAsync(bytes, ct); file.Flush(flushToDisk: true); }
        File.Move(pending, path, overwrite: false); ExecutionDirectory.Flush(root);
    }

    internal static async Task RecoverAsync(NodeConfig config, ExecutionCoreClient core, Guid id, long generation, bool report, CancellationToken ct)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct); bound.CancelAfter(TimeSpan.FromSeconds(25));
        await using var launcher = await NodeLauncherConnection.ConnectAsync(config.Execution!, bound.Token, RepositoryApplicationProtocol.Profile);
        await launcher.SendAsync(new(1, "recover", id, generation, RepositoryApplicationProtocol.Profile), bound.Token);
        var response = await launcher.ReadAsync(bound.Token);
        if (response.Kind != "recovered" || response.ExecutionId != id || response.Generation != generation || response.ProcessStopped != true)
            throw new IOException("Application completion remains unconfirmed.");
        if (response.Body is not null)
        {
            var receipt = JsonSerializer.Deserialize(response.Body, RepositoryApplicationJson.Default.RepositoryApplicationReceipt);
            if (!RepositoryApplicationRules.Receipt(receipt) || receipt!.ExecutionId != id || receipt.Generation != generation)
                throw new IOException("Application recovery receipt differs.");
            await RetainAsync(config, receipt, bound.Token);
            if (report) await core.ApplicationReceiptAsync(id, new(generation, receipt), bound.Token);
        }
        // Recovery never publishes a fresh successful execution; only a previously acknowledged success remains success.
        if (report) await core.StoppedAsync(id, generation, bound.Token);
    }
}
