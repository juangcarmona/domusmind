using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace DomusMind.Node.Execution;

/// <summary>Linux-only filesystem boundary. The administrator owns all parent directories.</summary>
[SupportedOSPlatform("linux")]
internal static partial class ExecutionDirectory
{
    private const UnixFileMode PrivateDirectory = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    internal const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    internal static void EnsurePrivate(string path)
    {
        Directory.CreateDirectory(path, PrivateDirectory);
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0
            || File.GetUnixFileMode(path) != PrivateDirectory)
        {
            throw new IOException("Execution state requires a private directory without a symbolic link.");
        }
    }

    internal static FileStream Create(string path, FileMode mode) => new(path, new FileStreamOptions
    {
        Mode = mode,
        Access = FileAccess.ReadWrite,
        Share = FileShare.None,
        UnixCreateMode = PrivateFile
    });

    internal static void Flush(string path)
    {
        // Linux O_DIRECTORY | O_CLOEXEC. Never resolve a supplied task path here.
        var descriptor = Open(path, 0x10000 | 0x80000);
        if (descriptor < 0)
        {
            throw Failure();
        }

        try
        {
            if (Sync(descriptor) != 0)
            {
                throw Failure();
            }
        }
        finally
        {
            Close(descriptor);
        }
    }

    private static IOException Failure() => new("Execution directory could not be flushed.", new Win32Exception(Marshal.GetLastPInvokeError()));

    [LibraryImport("libc", EntryPoint = "open", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
    private static partial int Open(string path, int flags);

    [LibraryImport("libc", EntryPoint = "fsync", SetLastError = true)]
    private static partial int Sync(int descriptor);

    [LibraryImport("libc", EntryPoint = "close")]
    private static partial int Close(int descriptor);
}
