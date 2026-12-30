using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>One non-relaunchable reservation with independently bounded lifetime and witnessed runtime stop.</summary>
[SupportedOSPlatform("linux")]
internal static class LauncherSession
{
    internal static async Task RunAsync(LauncherConfiguration config, ExecutionChannel channel, LocalExecutionMessage start, CancellationToken ct, RepositoryInstallation? repository = null)
    {
        var preparation = start.Profile == RepositoryPreparationProtocol.Profile;
        using var journal = ExecutionJournal.Open(Path.Combine(config.StateDirectory, "journal"), start.ExecutionId);
        var reserved = journal.Reserve(start.SpecificationDigest!, start.Generation);
        var lease = new ExecutionLeaseWindow(TimeProvider.System, TimeSpan.FromSeconds(NodeExecutionProtocol.MaximumRuntimeSeconds),
            TimeSpan.FromSeconds(NodeExecutionProtocol.LeaseSeconds));
        lease.TryRenew(TimeSpan.FromMilliseconds(start.LeaseMilliseconds!.Value));
        using var execution = CancellationTokenSource.CreateLinkedTokenSource(ct);
        using var reading = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var control = new LauncherControl(channel, start, lease, execution);
        var reader = control.ReadAsync(reading.Token);
        var watcher = WatchAsync(lease, execution);
        Task? models = null;
        LauncherModelSocket? modelSocket = null;
        LocalEngineResult result = new(false, null, "execution_unknown");
        var state = "Unknown";
        var stopped = false;
        var phase = "admission";
        try
        {
            if (!reserved) throw new IOException("Existing intent cannot launch again.");
            if (preparation && repository is null || !await LauncherReadiness.CheckAsync(config, execution.Token,
                preparation ? RepositoryPreparationProtocol.RuntimeImage : NodeExecutionProtocol.RuntimeImage))
            {
                state = "Refused";
                result = new(false, null, "executor_unavailable");
                return;
            }
            journal.Append(start.Generation, ExecutionStage.Starting, DateTimeOffset.UtcNow);
            phase = "inventory";
            if ((await LauncherRuntime.InspectAsync(config, start.ExecutionId, execution.Token, start.Profile)).Exists)
                throw new IOException("An existing runtime requires reconciliation.");
            phase = "staging";
            var directory = preparation
                ? await RepositoryStaging.CreateAsync(config, start, repository!, execution.Token)
                : await LauncherStaging.CreateAsync(config, start, execution.Token);
            if (preparation) await RepositoryCustody.CreateAsync(config, start.ExecutionId, execution.Token);
            var nonce = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            modelSocket = new LauncherModelSocket(Path.Combine(directory, "model.sock"), nonce, preparation ? 8 : 4);
            var running = 0;
            models = modelSocket.RunAsync(async (id, body, token) =>
            {
                if (Interlocked.Exchange(ref running, 1) == 0)
                {
                    journal.Append(start.Generation, ExecutionStage.Running, DateTimeOffset.UtcNow);
                    await control.SendAsync("running", token);
                }
                return await control.ForwardAsync(id, body, token);
            }, execution.Token);
            phase = "creation";
            var created = await LauncherCommand.RunAsync("/usr/bin/docker",
                preparation ? RepositoryContainerPlan.Create(config, start.ExecutionId, nonce, UnixPeerIdentity.CurrentUserId)
                    : FixedContainerPlan.Create(config, start.ExecutionId, nonce, UnixPeerIdentity.CurrentUserId),
                config.StateDirectory, TimeSpan.FromSeconds(5), execution.Token);
            if (created.ExitCode != 0) throw new IOException("Runtime creation failed.");
            execution.Token.ThrowIfCancellationRequested();
            if (!lease.IsLive) throw new OperationCanceledException(execution.Token);
            await control.SendAsync("starting", execution.Token);
            phase = "engine";
            var guard = LauncherCommand.RunAsync("/usr/bin/systemd-run",
                FixedContainerPlan.Guard(start.ExecutionId, UnixPeerIdentity.CurrentUserId != 0), config.StateDirectory,
                TimeSpan.FromSeconds(NodeExecutionProtocol.MaximumRuntimeSeconds + 10), execution.Token);
            try
            {
                if (await Task.WhenAny(guard, models) == models) await models;
                var finished = await guard;
                result = finished.ExitCode == 0
                    ? JsonSerializer.Deserialize(finished.Output.Trim(), LocalExecutionJson.Default.LocalEngineResult)
                        ?? new(false, null, "engine_result_invalid")
                    : new(false, null, "engine_failed");
                if (result.Succeeded && result.Interpretation is not { Length: > 0 and <= NodeExecutionProtocol.MaximumInterpretationCharacters })
                    result = new(false, null, "engine_result_invalid");
                state = result.Succeeded ? "Succeeded" : "Failed";
            }
            finally
            {
                if (!preparation) execution.Cancel();
                await ObserveAsync(guard);
            }
            if (preparation)
            {
                phase = "preparation-stop";
                if (!await LauncherRuntime.StopAsync(config, start.ExecutionId, execution.Token, start.Profile))
                    throw new IOException("Preparation process stop is unconfirmed.");
                phase = "preparation-test";
                var test = result.Succeeded
                    ? await RepositoryTestRunner.RunAsync(config, start.ExecutionId, repository!.Source.TestRecipeSha256, execution.Token)
                    : RepositoryTestRunner.Read(config, start.ExecutionId, repository!.Source.TestRecipeSha256);
                phase = "preparation-capture";
                if (await RepositoryRecovery.CaptureAsync(config, start.ExecutionId, result.Interpretation, execution.Token) is null)
                    throw new IOException("Preparation capture is unavailable.");
                if (test.Outcome != "exited" || test.ExitCode != 0)
                {
                    state = test.Outcome == "unknown" ? "Unknown" : "Failed";
                    result = result with { Succeeded = false, FailureCode = "preparation_tests_unverified" };
                }
            }
        }
        catch (OperationCanceledException) { state = control.StopRequested ? "Cancelled" : "Unknown"; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException
            or System.ComponentModel.Win32Exception or System.Net.Sockets.SocketException)
        {
            state = "Unknown";
            Console.Error.WriteLine("executor_unknown execution=" + start.ExecutionId.ToString("N") + " phase=" + phase + " type=" + ex.GetType().Name);
        }
        finally
        {
            execution.Cancel();
            await ObserveAsync(watcher);
            if (models is not null) await ObserveAsync(models);
            modelSocket?.Dispose();
            using (var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(12)))
            {
                try { stopped = preparation ? await RepositoryRecovery.StopAsync(config, start.ExecutionId, cleanup.Token)
                        : await LauncherRuntime.StopAsync(config, start.ExecutionId, cleanup.Token);
                    if (preparation && stopped)
                    {
                        try { await RepositoryRecovery.CaptureAsync(config, start.ExecutionId, result.Interpretation, cleanup.Token); }
                        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or OperationCanceledException)
                        { if (state == "Succeeded") state = "Unknown"; }
                    } }
                catch (Exception ex) when (ex is IOException or OperationCanceledException or System.ComponentModel.Win32Exception) { }
            }
            if (!stopped || !reserved || state == "Succeeded" && (!lease.IsLive || reader.IsCompleted || ct.IsCancellationRequested)) state = "Unknown";
            else if (control.StopRequested) state = "Cancelled";
            if (state != "Succeeded") result = new(false, null, TerminalFailureCode(state, result.FailureCode));
            if (reserved)
            {
                try { journal.Append(start.Generation, Enum.Parse<ExecutionStage>(state), DateTimeOffset.UtcNow, stopped); }
                catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException)
                {
                    state = "Unknown";
                    result = new(false, null, "journal_uncertain");
                }
            }
            using (var reply = new CancellationTokenSource(TimeSpan.FromSeconds(3)))
            {
                try { await control.SendAsync("finished", reply.Token,
                    JsonSerializer.Serialize(result, LocalExecutionJson.Default.LocalEngineResult), stopped: stopped, state: state); }
                catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException) { }
            }
            reading.Cancel();
            await ObserveAsync(reader);
        }
    }

    internal static string TerminalFailureCode(string state, string? original) =>
        state == "Cancelled" ? "execution_cancelled" : original ?? "execution_unknown";

    private static async Task WatchAsync(ExecutionLeaseWindow lease, CancellationTokenSource execution)
    {
        while (!execution.IsCancellationRequested)
        {
            if (!lease.IsLive) { execution.Cancel(); return; }
            await Task.Delay(TimeSpan.FromMilliseconds(100), execution.Token);
        }
    }

    private static async Task ObserveAsync(Task task)
    {
        try { await task; }
        catch (Exception ex) when (ex is OperationCanceledException or IOException or JsonException or InvalidOperationException
            or System.ComponentModel.Win32Exception or System.Net.Sockets.SocketException or ObjectDisposedException) { }
    }
}
