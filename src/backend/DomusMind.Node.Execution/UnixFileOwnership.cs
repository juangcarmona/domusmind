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
}
