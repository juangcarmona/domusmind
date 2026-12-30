using System.Globalization;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Kernel-bounded volume custody is separate from the CLI lifetime. No host source path is accepted.</summary>
internal static class WorkspaceCustodyPlan
{
    internal const string Label = "domusmind.workspace=v1";
    internal static string Volume(Guid id) => Identity(id) + "-source";
    internal static string Custodian(Guid id) => Identity(id) + "-custodian";
    internal static string Mount(Guid id, bool readOnly = false) =>
        $"type=volume,source={Volume(id)},target=/workspace,volume-nocopy" + (readOnly ? ",readonly" : "");
    internal static string Options => "size=" + Number(RepositoryPreparationProtocol.WorkspaceBytes)
        + ",nr_inodes=" + Number(RepositoryPreparationProtocol.WorkspaceInodes) + ",uid=10000,gid=10000,mode=0700,noexec,nosuid,nodev";

    internal static string[] CreateVolume(Guid id) => [FixedContainerPlan.DockerHost, "volume", "create", "--driver", "local",
        "--label", Label, "--label", "domusmind.execution=" + id.ToString("N"),
        "--label", "domusmind.profile=" + RepositoryPreparationProtocol.Profile,
        "--opt", "type=tmpfs", "--opt", "device=tmpfs", "--opt", "o=" + Options, Volume(id)];

    internal static string[] CreateCustodian(Guid id) => [FixedContainerPlan.DockerHost, "create", "--pull", "never",
        "--name", Custodian(id), "--label", "domusmind.custodian=v1", "--label", Label,
        "--label", "domusmind.execution=" + id.ToString("N"), "--label", "domusmind.profile=" + RepositoryPreparationProtocol.Profile,
        "--network", "none", "--read-only", "--cap-drop", "ALL", "--security-opt", "no-new-privileges",
        "--user", "10000:10000", "--cpus", "0.1", "--memory", "33554432", "--memory-swap", "33554432",
        "--pids-limit", "8", "--ulimit", "nofile=32:32", "--log-driver", "none", "--no-healthcheck", "--restart", "no",
        "--mount", Mount(id, readOnly: true), "--entrypoint", "/bin/sleep", RepositoryPreparationProtocol.RuntimeImage, "infinity"];

    private static string Identity(Guid id) => id != Guid.Empty ? "domusmind-preparation-" + id.ToString("N")
        : throw new ArgumentException("Preparation identity required.", nameof(id));
    private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);
}
