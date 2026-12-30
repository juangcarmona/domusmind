using System.Net.Sockets;
using System.Runtime.Versioning;
using DomusMind.Node.Execution;

namespace DomusMind.Node.Tests.Execution;

[SupportedOSPlatform("linux")]
public sealed class UnixPeerIdentityTests
{
    [LinuxFact]
    public async Task An_accepted_socket_exposes_the_connecting_process_kernel_uid_in_both_directions()
    {
        var directory = Directory.CreateTempSubdirectory("domusmind-peer-").FullName;
        try
        {
            var path = Path.Combine(directory, "peer.sock");
            using var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            listener.Bind(new UnixDomainSocketEndPoint(path));
            listener.Listen(1);
            using var client = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await client.ConnectAsync(new UnixDomainSocketEndPoint(path), timeout.Token);
            using var accepted = await listener.AcceptAsync(timeout.Token);
            UnixPeerIdentity.UserId(accepted).Should().Be(UnixPeerIdentity.CurrentUserId);
            UnixPeerIdentity.UserId(client).Should().Be(UnixPeerIdentity.CurrentUserId);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private sealed class LinuxFactAttribute : FactAttribute
    {
        public LinuxFactAttribute()
        {
            if (!OperatingSystem.IsLinux()) Skip = "Kernel Unix peer credentials require Linux.";
        }
    }
}
