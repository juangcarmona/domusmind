using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace DomusMind.Node.Execution;

/// <summary>Kernel credentials, never a user ID supplied in a message.</summary>
[SupportedOSPlatform("linux")]
public static partial class UnixPeerIdentity
{
    public static uint UserId(Socket socket)
    {
        var length = (uint)Marshal.SizeOf<Credentials>();
        if (GetCredentials(socket.SafeHandle, 1, 17, out var peer, ref length) != 0 || length != Marshal.SizeOf<Credentials>())
            throw new SocketException(Marshal.GetLastPInvokeError());
        return peer.UserId;
    }

    public static uint CurrentUserId => EffectiveUserId();

    [StructLayout(LayoutKind.Sequential)]
    private struct Credentials
    {
        internal int ProcessId;
        internal uint UserId;
        internal uint GroupId;
    }

    [LibraryImport("libc", EntryPoint = "getsockopt", SetLastError = true)]
    private static partial int GetCredentials(SafeSocketHandle socket, int level, int name, out Credentials credentials, ref uint length);

    [LibraryImport("libc", EntryPoint = "geteuid")]
    private static partial uint EffectiveUserId();
}
