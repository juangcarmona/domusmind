using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Execution;

public sealed record ApplicationFileIdentity(ulong Inode, ulong Size, uint Links, uint UserId, ushort Mode, uint DeviceMajor,
    uint DeviceMinor, ulong MountId);

/// <summary>Linux statx and xattr checks for the administrator-enrolled atomic replacement boundary.</summary>
[SupportedOSPlatform("linux")]
public static partial class ApplicationFileBoundary
{
    public static ApplicationFileIdentity? Describe(string path)
    {
        if (!Path.IsPathFullyQualified(path) || Statx(-100, path, 0x100 | 0x800, 0x17ff, out var s) != 0
            || (s.Mask & 0x170f) != 0x170f) return null;
        return new(s.Inode, s.Size, s.Links, s.UserId, s.Mode, s.DeviceMajor, s.DeviceMinor, s.MountId);
    }

    public static ApplicationFileIdentity? PlainFile(string path, uint administrator)
    {
        if (!UnixFileOwnership.IsAdministratorFile(path, administrator, executable: false)
            || Describe(path) is not { Links: 1 } file || file.UserId != administrator
            || file.Mode != (0x8000 | 0x1a4) || file.Size > RepositoryApplicationProtocol.MaximumFileBytes
            || ListAttributes(path, 0, 0) != 0) return null;
        return file;
    }

    public static bool PrivateStaging(string parent, string staging, uint administrator)
    {
        if (!UnixFileOwnership.IsAdministratorDirectory(staging, administrator, privateAccess: true)
            || !UnixFileOwnership.IsAdministratorDirectory(parent, administrator, privateAccess: false)
            || Describe(parent) is not { } target || Describe(staging) is not { } temporary
            || temporary.Mode != (0x4000 | 0x1c0) || ListAttributes(staging, 0, 0) != 0) return false;
        return target.MountId == temporary.MountId && target.DeviceMajor == temporary.DeviceMajor && target.DeviceMinor == temporary.DeviceMinor;
    }

    // Linux struct statx is a documented 256-byte record; offsets match linux/stat.h.
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private struct Stat
    {
        [FieldOffset(0)] internal uint Mask;
        [FieldOffset(16)] internal uint Links;
        [FieldOffset(20)] internal uint UserId;
        [FieldOffset(28)] internal ushort Mode;
        [FieldOffset(32)] internal ulong Inode;
        [FieldOffset(40)] internal ulong Size;
        [FieldOffset(136)] internal uint DeviceMajor;
        [FieldOffset(140)] internal uint DeviceMinor;
        [FieldOffset(144)] internal ulong MountId;
    }
    [LibraryImport("libc", EntryPoint = "statx", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
    private static partial int Statx(int directory, string path, int flags, uint mask, out Stat stat);
    [LibraryImport("libc", EntryPoint = "llistxattr", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
    private static partial nint ListAttributes(string path, nint list, nuint size);
}
