namespace DomusMind.Node.Readers;

/// <summary>Disk size for one mount point, in bytes.</summary>
public sealed record DiskUsage(long TotalBytes, long FreeBytes);

/// <summary>The machine facts the readers need. The real adapter reads /proc; tests use a fake (ADR-0019).</summary>
public interface IHostProbe
{
    string? ReadUptime();

    string? ReadLoadAverage();

    string? ReadMemoryInfo();

    DiskUsage? ReadDisk(string mount);
}
