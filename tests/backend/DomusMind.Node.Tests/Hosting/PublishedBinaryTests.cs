using System.Diagnostics;
using DomusMind.Node.Tests.Support;

namespace DomusMind.Node.Tests.Hosting;

/// <summary>
/// Runs the Native AOT binary against the in-process core. Gated on <c>DOMUSMIND_NODE_BINARY</c> (the path of the published
/// executable), because publishing needs a native linker; CI sets it after <c>dotnet publish</c>.
/// </summary>
[Collection("node-core")]
public sealed class PublishedBinaryTests
{
    private static readonly string? Binary = Environment.GetEnvironmentVariable("DOMUSMIND_NODE_BINARY");

    [Fact]
    public async Task The_published_binary_enrols_then_answers_a_listed_reading_over_mutual_tls()
    {
        if (string.IsNullOrEmpty(Binary) || !OperatingSystem.IsLinux())
        {
            return;
        }

        using var ca = TestCa.Create("Test Operator CA");
        using var client = ca.IssueClient("node-a");
        await using var core = await TestCore.StartAsync(ca, ca.IssueServer());
        core.BoundFingerprints.Add(client.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256));
        using var files = new NodeFiles(ca.Certificate, client, core.BaseAddress);

        var enrol = await StartAsync("enrol", files.ConfigPath, "marker-token-8841");
        (await enrol.WaitAsync()).Should().Be(0);
        core.EnrolmentBodies.Should().ContainSingle().Which.Should().Contain("marker-token-8841");

        core.Pending.Enqueue(Samples.Request("uptime", key: "k1"));
        var run = await StartAsync("run", files.ConfigPath);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        while (core.Reported.IsEmpty && !timeout.IsCancellationRequested)
        {
            await Task.Delay(100);
        }

        run.Stop();
        await run.WaitAsync();
        core.Reported.Should().ContainSingle().Which.Status.Should().Be(DomusMind.Node.Protocol.NodeResultStatus.Succeeded);
        File.Exists(Path.Combine(files.MetricsDirectory, "domusmind_node.prom")).Should().BeTrue();
    }

    private static Task<Running> StartAsync(params string[] args)
    {
        var info = new ProcessStartInfo(Binary!) { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in args)
        {
            info.ArgumentList.Add(arg);
        }

        var process = Process.Start(info)!;
        _ = process.StandardOutput.ReadToEndAsync();
        _ = process.StandardError.ReadToEndAsync();
        return Task.FromResult(new Running(process));
    }

    private sealed class Running(Process process)
    {
        public void Stop() => process.Kill(entireProcessTree: false);

        public async Task<int> WaitAsync()
        {
            await process.WaitForExitAsync();
            return process.ExitCode;
        }
    }
}
