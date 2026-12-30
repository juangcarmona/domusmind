using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Two fixed envelopes: a writable disposable preparation, then a separate read-only-source test process.</summary>
internal static class RepositoryContainerPlan
{
    internal static string TestName(Guid id) => "domusmind-preparation-test-" + id.ToString("N");

    internal static string[] Create(LauncherConfiguration config, Guid id, string nonce, uint launcherUser)
    {
        if (id == Guid.Empty || nonce.Length != 64 || !nonce.All(char.IsAsciiHexDigit)) throw new ArgumentException("Execution identity and nonce required.");
        var directory = FixedContainerPlan.DirectoryPath(config, id);
        return [FixedContainerPlan.DockerHost, "create", "--pull", "never", "--name", FixedContainerPlan.Name(id),
            "--label", "domusmind.executor=v1", "--label", "domusmind.execution=" + id.ToString("N"),
            "--label", "domusmind.profile=" + RepositoryPreparationProtocol.Profile,
            "--network", "none", "--read-only", "--cap-drop", "ALL", "--security-opt", "no-new-privileges",
            "--user", "10000:10000", "--cpus", "1", "--memory", "1073741824", "--memory-swap", "1073741824",
            "--pids-limit", "128", "--ulimit", "nofile=256:256", "--log-driver", "none", "--no-healthcheck",
            "--tmpfs", "/home/agent:rw,nosuid,nodev,size=67108864,mode=700,uid=10000,gid=10000",
            "--tmpfs", "/tmp:rw,nosuid,nodev,size=134217728,mode=1777,uid=10000,gid=10000",
            "--env", "DOMUSMIND_MODEL_NONCE=" + nonce, "--env", "DOMUSMIND_LAUNCHER_UID=" + launcherUser.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "--mount", $"type=bind,src={Path.Combine(directory, "opencode")},dst=/engine/opencode,readonly",
            "--mount", $"type=bind,src={Path.Combine(directory, "worker")},dst=/engine/worker,readonly",
            "--mount", $"type=bind,src={Path.Combine(directory, "model.sock")},dst=/engine/model.sock,readonly",
            "--mount", $"type=bind,src={Path.Combine(directory, "preparation.json")},dst=/input/preparation.json,readonly",
            "--mount", $"type=bind,src={Path.Combine(directory, "question.json")},dst=/evidence/question.json,readonly",
            "--mount", WorkspaceCustodyPlan.Mount(id), "--workdir", "/evidence",
            RepositoryPreparationProtocol.RuntimeImage, "/engine/worker", "prepare"];
    }

    internal static string[] CreateTest(LauncherConfiguration config, Guid id) =>
        [FixedContainerPlan.DockerHost, "create", "--pull", "never", "--name", TestName(id),
            "--label", "domusmind.executor=v1", "--label", "domusmind.preparation-test=v1", "--label", "domusmind.execution=" + id.ToString("N"),
            "--label", "domusmind.profile=" + RepositoryPreparationProtocol.Profile,
            "--network", "none", "--read-only", "--cap-drop", "ALL", "--security-opt", "no-new-privileges",
            "--user", "10000:10000", "--cpus", "0.5", "--memory", "268435456", "--memory-swap", "268435456",
            "--pids-limit", "32", "--ulimit", "nofile=128:128", "--log-driver", "none", "--no-healthcheck",
            "--tmpfs", "/tmp:rw,nosuid,nodev,noexec,size=33554432,nr_inodes=256,mode=1777",
            "--env", "HOME=/tmp", "--env", "NODE_ENV=test", "--mount", WorkspaceCustodyPlan.Mount(id, readOnly: true),
            "--mount", $"type=bind,src={Path.Combine(FixedContainerPlan.DirectoryPath(config, id), "tests.mjs")},dst=/recipe/tests.mjs,readonly",
            "--workdir", "/workspace", "--entrypoint", "/usr/local/bin/node", RepositoryPreparationProtocol.RuntimeImage,
            "--test", "/recipe/tests.mjs"];

    internal static string[] TestGuard(Guid id, bool userManager) =>
        [.. userManager ? new[] { "--user" } : [], "--quiet", "--collect", "--wait", "--pipe", "--unit", TestName(id) + ".service",
            "--property=RuntimeMaxSec=10", "--property=TimeoutStopSec=5", "--property=KillMode=control-group", "--property=Restart=no",
            "--property=Environment=HOME=/nonexistent DOCKER_CONFIG=/nonexistent/domusmind-executor PATH=/usr/bin:/bin",
            "--property=UnsetEnvironment=DOCKER_HOST DOCKER_CONTEXT DOCKER_TLS_VERIFY DOCKER_CERT_PATH DOCKER_API_VERSION",
            "--property=ExecStopPost=-/usr/bin/docker " + FixedContainerPlan.DockerHost + " kill " + TestName(id),
            "--", "/usr/bin/docker", FixedContainerPlan.DockerHost, "start", "--attach", TestName(id)];
}
