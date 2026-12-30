using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Executor;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

/// <summary>Actual file and duplex session; /usr/bin/true is an explicit installation-guard stand-in, not native qualification.</summary>
[SupportedOSPlatform("linux")]
public sealed class ApplicationSessionTests
{
    [ApplicationFileFact]
    public async Task Pre_effect_HEAD_and_storage_refusals_are_durable_do_not_block_and_never_relaunch()
    {
        foreach (var closedStorage in new[] { false, true })
        {
            using var fixture = new ApplicationInstallationTests.Target();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var ct = timeout.Token;
            var capacity = Path.Combine(fixture.Root, "capacity.json");
            var capacityBody = JsonSerializer.Serialize(new { admit_development = true,
                boot_id = (await File.ReadAllTextAsync("/proc/sys/kernel/random/boot_id", ct)).Trim(),
                observed_monotonic = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency });
            await File.WriteAllTextAsync(capacity, capacityBody, ct);
            File.SetUnixFileMode(capacity, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            var guard = new FileInfo("/usr/bin/true").ResolveLinkTarget(true)?.FullName ?? "/usr/bin/true";
            var config = fixture.Config with { WorkerBinary = guard, StorageGuard = guard, CapacityReport = capacity,
                WorkerSha256 = Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(guard, ct))) };
            var target = ApplicationInstallation.Load(config)!;
            var (artifact, binding) = ApplicationInstallationTests.Prepare(target);
            var directory = FixedContainerPlan.DirectoryPath(config, artifact.ExecutionId); ExecutionDirectory.EnsurePrivate(directory);
            var path = Path.Combine(directory, "artifact.json");
            await File.WriteAllBytesAsync(path, JsonSerializer.SerializeToUtf8Bytes(artifact, RepositoryPreparationJson.Default.RepositoryPreparationArtifact), ct);
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            using (var journal = ExecutionJournal.Open(Path.Combine(config.StateDirectory, "journal"), artifact.ExecutionId))
            { journal.Reserve(new string('c', 64), 1); journal.Append(1, ExecutionStage.Succeeded, DateTimeOffset.UtcNow, true); }
            var start = new LocalExecutionMessage(1, "start", Guid.NewGuid(), 1, RepositoryApplicationProtocol.Profile, new string('a', 64),
                LeaseMilliseconds: 15000, Body: JsonSerializer.Serialize(binding, RepositoryApplicationJson.Default.RepositoryApplicationBinding));
            if (closedStorage) await File.WriteAllTextAsync(capacity, capacityBody.Replace("true", "false"), ct);
            else await File.WriteAllTextAsync(Path.Combine(fixture.Root, ".git", "HEAD"), new string('e', 40) + "\n", ct);
            var refused = await RunAsync(config, start, binding, ct);
            refused.State.Should().Be("Refused"); refused.ProcessStopped.Should().BeTrue();
            ApplicationRecords.Intent(config, start.ExecutionId).Should().BeNull();
            using (var journal = ExecutionJournal.Open(ApplicationRecords.JournalRoot(config), start.ExecutionId))
                ApplicationRecords.RefusedBeforeEffect(journal).Should().BeTrue();
            await File.WriteAllTextAsync(capacity, capacityBody, ct);
            await File.WriteAllTextAsync(Path.Combine(fixture.Root, ".git", "HEAD"), target.Target.BaseRevision + "\n", ct);
            ApplicationLauncher.Unresolved(config, target.Target).Should().BeFalse();
            (await RunAsync(config, start, binding, ct)).State.Should().Be("Refused");
            (await File.ReadAllTextAsync(fixture.File, ct)).Should().Be(artifact.Changes[0].Before);
            (await RunAsync(config, start with { ExecutionId = Guid.NewGuid() }, binding, ct)).State.Should().Be("Succeeded");
        }
    }

    [ApplicationFileFact]
    public async Task The_session_delivers_its_durable_terminal_receipt_before_stopping_the_control_reader_and_replay_cannot_write_again()
    {
        using var fixture = new ApplicationInstallationTests.Target();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var ct = timeout.Token;
        var capacity = Path.Combine(fixture.Root, "capacity.json");
        await File.WriteAllTextAsync(capacity, JsonSerializer.Serialize(new { admit_development = true,
            boot_id = (await File.ReadAllTextAsync("/proc/sys/kernel/random/boot_id", ct)).Trim(),
            observed_monotonic = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency }), ct);
        File.SetUnixFileMode(capacity, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        var guard = new FileInfo("/usr/bin/true").ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? "/usr/bin/true";
        var config = fixture.Config with { WorkerBinary = guard, StorageGuard = guard, CapacityReport = capacity,
            WorkerSha256 = Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(guard, ct))) };
        var installation = ApplicationInstallation.Load(config)!;
        var (artifact, binding) = ApplicationInstallationTests.Prepare(installation);
        var directory = FixedContainerPlan.DirectoryPath(config, artifact.ExecutionId); ExecutionDirectory.EnsurePrivate(directory);
        var artifactPath = Path.Combine(directory, "artifact.json");
        await File.WriteAllBytesAsync(artifactPath, JsonSerializer.SerializeToUtf8Bytes(artifact, RepositoryPreparationJson.Default.RepositoryPreparationArtifact), ct);
        File.SetUnixFileMode(artifactPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        using (var journal = ExecutionJournal.Open(Path.Combine(config.StateDirectory, "journal"), artifact.ExecutionId))
        { journal.Reserve(new string('c', 64), 1); journal.Append(1, ExecutionStage.Succeeded, DateTimeOffset.UtcNow, true); }
        ApplicationLauncher.Prepared(config, binding).Should().NotBeNull();
        (await LauncherReadiness.CheckApplicationAsync(config, ct)).Should().BeTrue();
        var start = new LocalExecutionMessage(1, "start", Guid.NewGuid(), 1, RepositoryApplicationProtocol.Profile, new string('a', 64),
            LeaseMilliseconds: 15000, Body: JsonSerializer.Serialize(binding, RepositoryApplicationJson.Default.RepositoryApplicationBinding));
        var first = await RunAsync(config, start, binding, ct);
        first.Kind.Should().Be("finished"); first.State.Should().Be("Succeeded"); first.ProcessStopped.Should().BeTrue();
        var receipt = JsonSerializer.Deserialize(first.Body!, RepositoryApplicationJson.Default.RepositoryApplicationReceipt)!;
        receipt.Outcome.Should().Be("applied"); ApplicationRecords.Receipt(config, start.ExecutionId).Should().Be(receipt);
        var identity = ApplicationFileBoundary.PlainFile(fixture.File, UnixPeerIdentity.CurrentUserId);
        var replay = await RunAsync(config, start, binding, ct);
        replay.Body.Should().Be(first.Body); replay.State.Should().Be("Succeeded");
        ApplicationFileBoundary.PlainFile(fixture.File, UnixPeerIdentity.CurrentUserId).Should().Be(identity);
    }

    private static async Task<LocalExecutionMessage> RunAsync(LauncherConfiguration config, LocalExecutionMessage start,
        RepositoryApplicationBinding binding, CancellationToken ct)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        using var client = new TcpClient(); await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port, ct);
        using var accepted = await listener.AcceptTcpClientAsync(ct);
        await using var launcher = new ExecutionChannel(accepted.GetStream()); await using var node = new ExecutionChannel(client.GetStream());
        var session = ApplicationSession.RunAsync(config, launcher, start, binding, ct);
        LocalExecutionMessage terminal;
        do { terminal = JsonSerializer.Deserialize((await node.ReadAsync(ct))!, LocalExecutionJson.Default.LocalExecutionMessage)!; }
        while (terminal.Kind == "running");
        await session; return terminal;
    }
}
