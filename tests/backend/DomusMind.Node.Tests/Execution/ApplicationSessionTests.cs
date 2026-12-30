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
