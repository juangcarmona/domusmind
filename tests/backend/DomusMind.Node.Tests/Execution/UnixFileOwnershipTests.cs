using System.Runtime.Versioning;
using DomusMind.Node.Execution;

namespace DomusMind.Node.Tests.Execution;

[SupportedOSPlatform("linux")]
public sealed class UnixFileOwnershipTests
{
    [LinuxFact]
    public void Kernel_file_ownership_refuses_shared_writes_and_symbolic_substitution()
    {
        // The development TMPDIR can have a deliberately shared ancestor; this test needs a trusted sticky parent.
        var root = Directory.CreateDirectory(Path.Combine("/tmp", "domusmind-owned-" + Guid.NewGuid().ToString("N")),
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute).FullName;
        try
        {
            var file = Path.Combine(root, "installed");
            File.WriteAllText(file, "synthetic executable artifact");
            File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserExecute | UnixFileMode.GroupRead
                | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            UnixFileOwnership.IsAdministratorFile(file, UnixPeerIdentity.CurrentUserId, executable: true).Should().BeTrue();
            File.SetUnixFileMode(file, File.GetUnixFileMode(file) | UnixFileMode.GroupWrite);
            UnixFileOwnership.IsAdministratorFile(file, UnixPeerIdentity.CurrentUserId, executable: true).Should().BeFalse();
            var link = Path.Combine(root, "substituted");
            File.CreateSymbolicLink(link, "/etc/passwd");
            UnixFileOwnership.IsAdministratorFile(link, UnixPeerIdentity.CurrentUserId, executable: false).Should().BeFalse();
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    private sealed class LinuxFactAttribute : FactAttribute
    {
        public LinuxFactAttribute()
        {
            if (!OperatingSystem.IsLinux()) Skip = "Linux statx ownership qualification.";
        }
    }
}
