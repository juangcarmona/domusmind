using System.Globalization;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>The one closed sandbox envelope. A request can select its GUID, never a path, argument or resource limit.</summary>
internal static class FixedContainerPlan
{
    internal const string DockerHost = "--host=unix:///var/run/docker.sock";
    internal static string Name(Guid id) => "domusmind-engine-" + id.ToString("N");
    internal static string Unit(Guid id) => Name(id) + ".service";
    internal static string DirectoryPath(LauncherConfiguration config, Guid id) => Path.Combine(config.StateDirectory, id.ToString("N"));

    internal static string[] Create(LauncherConfiguration config, Guid id, string nonce, uint launcherUser)
    {
        if (id == Guid.Empty || nonce.Length != 64 || !nonce.All(char.IsAsciiHexDigit)) throw new ArgumentException("Execution identity and nonce required.");
        var directory = DirectoryPath(config, id);
        return [DockerHost, "create", "--pull", "never", "--name", Name(id),
            "--label", "domusmind.executor=v1", "--label", "domusmind.execution=" + id.ToString("N"),
            "--label", "domusmind.profile=" + NodeExecutionProtocol.Profile,
            "--network", "none", "--read-only", "--cap-drop", "ALL", "--security-opt", "no-new-privileges",
            "--user", "10000:10000", "--cpus", Number(NodeExecutionProtocol.CpuLimit),
            "--memory", Number(NodeExecutionProtocol.MemoryLimitBytes), "--memory-swap", Number(NodeExecutionProtocol.MemoryLimitBytes),
            "--pids-limit", Number(NodeExecutionProtocol.ProcessLimit), "--ulimit", "nofile=256:256", "--log-driver", "none", "--no-healthcheck",
            "--tmpfs", $"/home/agent:rw,nosuid,nodev,size={Number(NodeExecutionProtocol.HomeLimitBytes)},mode=700,uid=10000,gid=10000",
            "--tmpfs", $"/tmp:rw,nosuid,nodev,size={Number(NodeExecutionProtocol.TemporaryLimitBytes)},mode=1777,uid=10000,gid=10000",
            "--env", "DOMUSMIND_MODEL_NONCE=" + nonce, "--env", "DOMUSMIND_LAUNCHER_UID=" + Number(launcherUser),
            "--mount", $"type=bind,src={Path.Combine(directory, "opencode")},dst=/engine/opencode,readonly",
            "--mount", $"type=bind,src={Path.Combine(directory, "worker")},dst=/engine/worker,readonly",
            "--mount", $"type=bind,src={Path.Combine(directory, "model.sock")},dst=/engine/model.sock,readonly",
            "--mount", $"type=bind,src={Path.Combine(directory, "observation.json")},dst=/evidence/observation.json,readonly",
            "--workdir", "/evidence", NodeExecutionProtocol.RuntimeImage, "/engine/worker", "relay"];
    }

    internal static string[] Guard(Guid id, bool userManager) =>
        [.. userManager ? new[] { "--user" } : [], "--quiet", "--collect", "--wait", "--pipe", "--unit", Unit(id),
            "--property=RuntimeMaxSec=" + Number(NodeExecutionProtocol.MaximumRuntimeSeconds), "--property=TimeoutStopSec=10",
            "--property=KillMode=control-group", "--property=Restart=no",
            "--property=Environment=HOME=/nonexistent DOCKER_CONFIG=/nonexistent/domusmind-executor PATH=/usr/bin:/bin",
            "--property=UnsetEnvironment=DOCKER_HOST DOCKER_CONTEXT DOCKER_TLS_VERIFY DOCKER_CERT_PATH DOCKER_API_VERSION",
            "--property=ExecStopPost=-/usr/bin/docker " + DockerHost + " kill " + Name(id),
            "--", "/usr/bin/docker", DockerHost, "start", "--attach", Name(id)];

    private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);
}
