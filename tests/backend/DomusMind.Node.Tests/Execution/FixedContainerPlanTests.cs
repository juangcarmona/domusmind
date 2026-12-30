using DomusMind.Node.Executor;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

public sealed class FixedContainerPlanTests
{
    private static readonly LauncherConfiguration Configuration = new(1, true, 1234, "/run/executor/control.sock", "/private/executor",
        "/installed/opencode", "/installed/worker", new string('a', 64), "/run/capacity.json", "/installed/storage-guard");

    [Fact]
    public void Installation_paths_are_bounded_by_utf8_socket_bytes_including_the_execution_subdirectory()
    {
        LauncherConfiguration.PathsFitUnixSockets(Configuration).Should().BeTrue();
        LauncherConfiguration.PathsFitUnixSockets(Configuration with { StateDirectory = "/tmp/" + new string('a', 60) }).Should().BeFalse();
        LauncherConfiguration.PathsFitUnixSockets(Configuration with { SocketPath = "/tmp/" + new string('é', 50) }).Should().BeFalse();
    }

    [Fact]
    public void The_fixed_plan_has_no_host_network_socket_or_writable_host_mount_and_no_persistent_docker_log()
    {
        var id = Guid.NewGuid();
        var plan = FixedContainerPlan.Create(Configuration, id, new string('b', 64), 0);
        Value("--network").Should().Be("none");
        Value("--user").Should().Be("10000:10000");
        Value("--log-driver").Should().Be("none");
        Value("--memory-swap").Should().Be(Value("--memory"));
        plan.Should().Contain("--read-only").And.Contain("no-new-privileges").And.NotContain("--privileged");
        plan[^3].Should().Be(NodeExecutionProtocol.RuntimeImage);
        var mounts = plan.Select((value, index) => (value, index)).Where(x => x.value == "--mount").Select(x => plan[x.index + 1]).ToArray();
        mounts.Should().HaveCount(4).And.OnlyContain(mount => mount.EndsWith(",readonly", StringComparison.Ordinal)
            && mount.StartsWith("type=bind,src=/private/executor/" + id.ToString("N") + "/", StringComparison.Ordinal));
        mounts.Should().NotContain(mount => mount.Contains("docker.sock", StringComparison.Ordinal));
        string Value(string key) => plan[Array.IndexOf(plan, key) + 1];
    }

    [Fact]
    public void Independent_guard_explicitly_kills_the_one_container_when_the_attach_process_stops()
    {
        var id = Guid.NewGuid();
        var guard = FixedContainerPlan.Guard(id, userManager: true);
        guard.Should().Contain("--user").And.Contain("--property=RuntimeMaxSec=60");
        guard.Should().Contain("--property=ExecStopPost=-/usr/bin/docker --host=unix:///var/run/docker.sock kill " + FixedContainerPlan.Name(id));
        guard[^1].Should().Be(FixedContainerPlan.Name(id));
        FixedContainerPlan.Guard(id, userManager: false).Should().NotContain("--user");
    }
}
