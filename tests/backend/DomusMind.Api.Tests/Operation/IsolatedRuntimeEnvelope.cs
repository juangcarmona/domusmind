using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Api.Tests.ModelGateway;
using DomusMind.Api.Tests.Platform;
using DomusMind.Node.Protocol;

namespace DomusMind.Api.Tests.Operation;

[SupportedOSPlatform("linux")]
internal static class IsolatedRuntimeEnvelope
{
    internal static async Task AssertAsync(Guid id)
    {
        using var document = JsonDocument.Parse(await NativeLauncherProcess.DockerAsync(["inspect", "domusmind-engine-" + id.ToString("N")]));
        var container = document.RootElement[0];
        container.GetProperty("Image").GetString().Should().Be(NodeExecutionProtocol.RuntimeImage);
        container.GetProperty("Config").GetProperty("Labels").GetProperty("domusmind.profile").GetString().Should().Be(NodeExecutionProtocol.Profile);
        container.GetProperty("State").GetProperty("Running").GetBoolean().Should().BeTrue();
        var host = container.GetProperty("HostConfig");
        host.GetProperty("NetworkMode").GetString().Should().Be("none");
        host.GetProperty("ReadonlyRootfs").GetBoolean().Should().BeTrue();
        host.GetProperty("Memory").GetInt64().Should().Be(NodeExecutionProtocol.MemoryLimitBytes);
        host.GetProperty("MemorySwap").GetInt64().Should().Be(NodeExecutionProtocol.MemoryLimitBytes);
        host.GetProperty("NanoCpus").GetInt64().Should().Be(1_000_000_000);
        host.GetProperty("PidsLimit").GetInt64().Should().Be(NodeExecutionProtocol.ProcessLimit);
        host.GetProperty("LogConfig").GetProperty("Type").GetString().Should().Be("none");
        host.GetProperty("CapDrop").EnumerateArray().Select(value => value.GetString()).Should().Contain("ALL");
        host.GetProperty("SecurityOpt").EnumerateArray().Select(value => value.GetString()).Should().Contain("no-new-privileges");
        container.GetProperty("Config").GetProperty("User").GetString().Should().Be("10000:10000");
        var mounts = container.GetProperty("Mounts").EnumerateArray().ToArray();
        mounts.Should().HaveCount(4).And.OnlyContain(mount => !mount.GetProperty("RW").GetBoolean()
            && !mount.GetProperty("Source").GetString()!.Contains("docker.sock", StringComparison.Ordinal));
        mounts.Select(mount => mount.GetProperty("Destination").GetString()).Should().BeEquivalentTo(
            "/engine/opencode", "/engine/worker", "/engine/model.sock", "/evidence/observation.json");
        // Inspect only names: private per-run nonce values must never enter a failed-assertion report.
        var environmentNames = container.GetProperty("Config").GetProperty("Env").EnumerateArray()
            .Select(value => value.GetString()!.Split('=')[0]).ToArray();
        environmentNames.Should().NotContain(name => name.EndsWith("API_KEY", StringComparison.Ordinal)
            || name.Contains("TOKEN", StringComparison.Ordinal) || name.StartsWith("DOCKER_", StringComparison.Ordinal));
    }

    internal static async Task AssertCancelledReceiptAsync(AgentApiDatabase database, Guid root, CancellationToken ct)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct);
        bound.CancelAfter(TimeSpan.FromSeconds(10));
        while (true)
        {
            var receipts = (await GatewayHost.ModelCallsAsync(database)).Where(row => Equals(row["item_id"], root)).ToArray();
            if (receipts.Length > 0)
            {
                receipts.Should().ContainSingle();
                receipts[0]["status"].Should().Be("cancelled");
                receipts[0]["prompt_tokens"].Should().BeNull();
                receipts[0]["completion_tokens"].Should().BeNull();
                return;
            }
            await Task.Delay(50, bound.Token);
        }
    }
}
