using System.Text.Json;
using System.Runtime.Versioning;
using DomusMind.Api.Tests.ModelGateway;
using DomusMind.Node.Protocol;

namespace DomusMind.Api.Tests.Operation;

[SupportedOSPlatform("linux")]
internal static class RepositoryRuntimeEnvelope
{
    internal static async Task AssertAsync(Guid id)
    {
        using var inspection = JsonDocument.Parse(await NativeLauncherProcess.DockerAsync(["inspect", "domusmind-engine-" + id.ToString("N")]));
        var container = inspection.RootElement[0];
        container.GetProperty("Image").GetString().Should().Be(RepositoryPreparationProtocol.RuntimeImage);
        var host = container.GetProperty("HostConfig");
        host.GetProperty("NetworkMode").GetString().Should().Be("none");
        host.GetProperty("ReadonlyRootfs").GetBoolean().Should().BeTrue();
        host.GetProperty("Memory").GetInt64().Should().Be(NodeExecutionProtocol.MemoryLimitBytes);
        host.GetProperty("PidsLimit").GetInt32().Should().Be(128);
        host.GetProperty("NanoCpus").GetInt64().Should().Be(1000000000);
        var config = container.GetProperty("Config");
        config.GetProperty("User").GetString().Should().Be("10000:10000");
        config.GetProperty("WorkingDir").GetString().Should().Be("/evidence");
        var mounts = container.GetProperty("Mounts").EnumerateArray().ToArray();
        mounts.Should().HaveCount(6);
        mounts.Where(m => m.GetProperty("RW").GetBoolean()).Select(m => m.GetProperty("Destination").GetString()).Should().Equal("/workspace");
        mounts.Single(m => m.GetProperty("Destination").GetString() == "/workspace").GetProperty("Name").GetString()
            .Should().Be("domusmind-preparation-" + id.ToString("N") + "-source");
    }

    internal static Task<string> SnapshotAsync(Guid id) => NativeLauncherProcess.DockerAsync(
        ["inspect", "--format", "{{.Id}}|{{.State.StartedAt}}", "domusmind-engine-" + id.ToString("N")]);

    internal static async Task WaitForReleasedAsync(Guid id, CancellationToken ct)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct);
        bound.CancelAfter(TimeSpan.FromSeconds(15));
        while (true)
        {
            var remaining = await NativeLauncherProcess.DockerAsync(["container", "ls", "--all", "--filter", "label=domusmind.execution=" + id.ToString("N"), "--format", "{{.ID}}"]);
            var volumes = await NativeLauncherProcess.DockerAsync(["volume", "ls", "--filter", "label=domusmind.execution=" + id.ToString("N"), "--format", "{{.Name}}"]);
            if (string.IsNullOrWhiteSpace(remaining) && string.IsNullOrWhiteSpace(volumes)) return;
            await Task.Delay(100, bound.Token);
        }
    }
}
