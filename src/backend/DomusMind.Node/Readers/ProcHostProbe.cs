namespace DomusMind.Node.Readers;

/// <summary>The real probe: /proc text files and the size of a listed mount. Read-only; a failure gives null.</summary>
public sealed class ProcHostProbe : IHostProbe
{
    public string? ReadUptime() => ReadText("/proc/uptime");

    public string? ReadLoadAverage() => ReadText("/proc/loadavg");

    public string? ReadMemoryInfo() => ReadText("/proc/meminfo");

    public DiskUsage? ReadDisk(string mount)
    {
        try
        {
            var drive = new DriveInfo(mount);
            return drive.IsReady ? new DiskUsage(drive.TotalSize, drive.AvailableFreeSpace) : null;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? ReadText(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
