using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Administrator service; the node authenticates through kernel peer identity, without administrative credentials.</summary>
[SupportedOSPlatform("linux")]
internal static class LauncherDaemon
{
    internal static async Task<int> RunAsync(string path, CancellationToken ct)
    {
        var config = LauncherConfiguration.Load(path);
        var owner = UnixPeerIdentity.CurrentUserId;
        if (config is null || config.SocketPath.Length > 100
            || !UnixFileOwnership.IsAdministratorDirectory(config.StateDirectory, owner, privateAccess: true)
            || !UnixFileOwnership.IsAdministratorDirectory(Path.GetDirectoryName(config.SocketPath)!, owner, privateAccess: false)) return 1;
        var lockPath = Path.Combine(config.StateDirectory, "launcher.lock");
        if (Path.Exists(lockPath) && !UnixFileOwnership.IsAdministratorFile(lockPath, owner, executable: false)) return 1;
        using var exclusive = new FileStream(lockPath, new FileStreamOptions
        {
            Mode = FileMode.OpenOrCreate, Access = FileAccess.ReadWrite, Share = FileShare.None,
            UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite
        });
        await RecoverTrackedAsync(config, ct);
        if (Path.Exists(config.SocketPath))
        {
            if (!UnixFileOwnership.IsOwnedSocket(config.SocketPath, config.NodeUserId)) return 1;
            File.Delete(config.SocketPath);
        }
        using var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        listener.Bind(new UnixDomainSocketEndPoint(config.SocketPath));
        File.SetUnixFileMode(config.SocketPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        if (owner != config.NodeUserId) UnixFileOwnership.AssignSocketOwner(config.SocketPath, config.NodeUserId);
        listener.Listen(1);
        try
        {
            while (!ct.IsCancellationRequested)
            {
                using var socket = await listener.AcceptAsync(ct);
                if (UnixPeerIdentity.UserId(socket) != config.NodeUserId) continue;
                await using var channel = new ExecutionChannel(new NetworkStream(socket, ownsSocket: false));
                try { await HandleAsync(config, channel, ct); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or OperationCanceledException
                    or InvalidOperationException or SocketException or System.ComponentModel.Win32Exception)
                {
                    Console.Error.WriteLine("executor_connection_refused type=" + ex.GetType().Name);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        finally
        {
            if (UnixFileOwnership.IsOwnedSocket(config.SocketPath, config.NodeUserId)) File.Delete(config.SocketPath);
        }
        return 0;
    }

    private static async Task RecoverTrackedAsync(LauncherConfiguration config, CancellationToken ct)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct);
        bound.CancelAfter(TimeSpan.FromSeconds(60));
        var root = Path.Combine(config.StateDirectory, "journal");
        ExecutionDirectory.EnsurePrivate(root);
        var directories = Directory.EnumerateDirectories(root).Take(33).ToArray();
        if (directories.Length > 32) throw new IOException("Execution history is at capacity.");
        foreach (var directory in directories)
        {
            if (!Guid.TryParseExact(Path.GetFileName(directory), "N", out var id)) throw new IOException("Execution history requires reconciliation.");
            using var journal = ExecutionJournal.Open(root, id);
            if (journal.ReadIntent() is null) throw new IOException("Execution intent requires reconciliation.");
            journal.ReadReceipts();
            var stopped = RepositoryRecovery.IsPreparation(config, id) ? await RepositoryRecovery.StopAsync(config, id, bound.Token)
                : await LauncherRuntime.StopAsync(config, id, bound.Token);
            if (!stopped) throw new IOException("Prior runtime stop remains unconfirmed.");
        }
    }

    private static async Task HandleAsync(LauncherConfiguration config, ExecutionChannel channel, CancellationToken ct)
    {
        byte[]? bytes;
        using (var initial = CancellationTokenSource.CreateLinkedTokenSource(ct))
        {
            initial.CancelAfter(TimeSpan.FromSeconds(3));
            bytes = await channel.ReadAsync(initial.Token);
        }
        if (bytes is null || bytes.Length > 65536) return;
        var message = JsonSerializer.Deserialize(bytes, LocalExecutionJson.Default.LocalExecutionMessage);
        if (message is null || message.Version != NodeExecutionProtocol.Version) return;
        if (message.Profile == RepositoryApplicationProtocol.Profile)
        {
            await ApplicationLauncher.HandleAsync(config, channel, message, ct);
            return;
        }
        if (message.Profile == RepositoryPreparationProtocol.Profile)
        {
            await RepositoryLauncher.HandleAsync(config, channel, message, ct);
            return;
        }
        if (message.Profile != NodeExecutionProtocol.Profile) return;
        var journalRoot = Path.Combine(config.StateDirectory, "journal");
        ExecutionDirectory.EnsurePrivate(journalRoot);
        var count = Directory.EnumerateDirectories(journalRoot).Take(33).Count();
        if (message.Kind == "availability" && message.ExecutionId == Guid.Empty && message.Generation == 0)
        {
            var ready = count < 32 && await LauncherReadiness.CheckAsync(config, ct);
            await ReplyAsync(channel, message with { Kind = "availability", Ready = ready }, ct);
        }
        else if (LauncherRequest.HasIdentity(message) && message.Kind == "recover" && message.Question is null
            && message.Evidence is null && message.Body is null && message.LeaseMilliseconds is null && message.CallId is null
            && message.StatusCode is null && message.SpecificationDigest is null && message.Ready is null
            && message.ProcessStopped is null && message.State is null)
        {
            if (count >= 32 && !Directory.Exists(Path.Combine(journalRoot, message.ExecutionId.ToString("N")))) return;
            using var journal = ExecutionJournal.Open(journalRoot, message.ExecutionId);
            // A cleanup-only reservation prevents a later start even when the claim was lost before local intent.
            journal.Reserve(new string('0', 64), message.Generation);
            var stopped = await LauncherRuntime.StopAsync(config, message.ExecutionId, ct);
            await ReplyAsync(channel, message with { Kind = "recovered", ProcessStopped = stopped, State = "Unknown" }, ct);
        }
        else if (LauncherRequest.CanStart(message))
        {
            if (count >= 32 && !Directory.Exists(Path.Combine(journalRoot, message.ExecutionId.ToString("N"))))
            {
                await ReplyAsync(channel, new(NodeExecutionProtocol.Version, "refused", message.ExecutionId, message.Generation,
                    NodeExecutionProtocol.Profile, State: "Refused"), ct);
                return;
            }
            await LauncherSession.RunAsync(config, channel, message, ct);
        }
    }

    private static Task ReplyAsync(ExecutionChannel channel, LocalExecutionMessage message, CancellationToken ct) =>
        channel.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(message, LocalExecutionJson.Default.LocalExecutionMessage), ct);
}
