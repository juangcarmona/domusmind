using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace DomusMind.Node.Execution;

/// <summary>Installation files and their parent directories must be outside an untrusted node account's write authority.</summary>
[SupportedOSPlatform("linux")]
public static partial class UnixFileOwnership
{
    public static bool IsAdministratorFile(string path, uint administrator, bool executable)
    {
        if (!Path.IsPathFullyQualified(path) || Stat(path, out var file) != 0 || (file.Mask & 0xb) != 0xb
            || (file.Mode & 0xf000) != 0x8000 || file.UserId != 0 && file.UserId != administrator
            || (file.Mode & 0x12) != 0 || executable && (file.Mode & 0x5) != 0x5) return false;
        return HasTrustedParents(path, administrator);
    }

    public static bool IsAdministratorDirectory(string path, uint administrator, bool privateAccess)
    {
        if (!Path.IsPathFullyQualified(path) || Stat(path, out var directory) != 0 || (directory.Mask & 0xb) != 0xb
            || (directory.Mode & 0xf000) != 0x4000 || directory.UserId != administrator
            || (directory.Mode & (privateAccess ? 0x3f : 0x12)) != 0) return false;
        return HasTrustedParents(path, administrator);
    }

    public static bool IsOwnedSocket(string path, uint owner) => Stat(path, out var file) == 0
        && (file.Mask & 0xb) == 0xb && (file.Mode & 0xf000) == 0xc000 && file.UserId == owner;

    public static void AssignSocketOwner(string path, uint owner)
    {
        if (!IsOwnedSocket(path, UnixPeerIdentity.CurrentUserId) || ChangeOwner(path, owner, uint.MaxValue) != 0)
            throw new IOException("Control socket ownership could not be established.");
    }

    private static bool HasTrustedParents(string path, uint administrator)
    {
        for (var directory = Directory.GetParent(path); directory is not null; directory = directory.Parent)
        {
            if (Stat(directory.FullName, out var parent) != 0 || (parent.Mask & 0xb) != 0xb || (parent.Mode & 0xf000) != 0x4000
                || parent.UserId != 0 && parent.UserId != administrator) return false;
            // A root-owned sticky parent such as /tmp cannot replace another owner's private child.
            if ((parent.Mode & 0x12) != 0 && (parent.UserId != 0 || (parent.Mode & 0x200) == 0)) return false;
        }
        return true;
    }

    private static int Stat(string path, out Metadata metadata) => Statx(-100, path, 0x100 | 0x800, 0xb, out metadata);

    // Linux statx has the same documented 256-byte layout across the supported architectures.
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private struct Metadata
    {
        [FieldOffset(0)] internal uint Mask;
        [FieldOffset(20)] internal uint UserId;
        [FieldOffset(28)] internal ushort Mode;
    }

    [LibraryImport("libc", EntryPoint = "statx", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
    private static partial int Statx(int directory, string path, int flags, uint mask, out Metadata metadata);

    [LibraryImport("libc", EntryPoint = "chown", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
    private static partial int ChangeOwner(string path, uint owner, uint group);
}
