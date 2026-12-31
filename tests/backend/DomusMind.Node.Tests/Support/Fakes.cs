using DomusMind.Node.Actions;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Readers;
using DomusMind.Node.Reporting;
using DomusMind.Node.Telemetry;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Node.Tests.Support;

internal sealed class FakeUnitControl : IUnitControl
{
    public List<string> Restarted { get; } = [];
    public List<string> Queried { get; } = [];
    public bool RestartSucceeds { get; set; } = true;
    public Exception? RestartThrows { get; set; }
    public UnitState? State { get; set; } = new("loaded", "active", "running");

    public Task<UnitState?> GetStateAsync(string unit, CancellationToken cancellationToken)
    {
        Queried.Add(unit);
        return Task.FromResult(State);
    }

    public Task<bool> RestartAsync(string unit, CancellationToken cancellationToken)
    {
        Restarted.Add(unit);
        return RestartThrows is null ? Task.FromResult(RestartSucceeds) : throw RestartThrows;
    }

    public List<string> Ran { get; } = [];
    public Func<string, bool> OnRun { get; set; } = _ => true;

    public Task<bool> RunAsync(string unit, TimeSpan limit, CancellationToken cancellationToken)
    {
        Ran.Add(unit);
        return Task.FromResult(OnRun(unit));
    }
}

internal sealed class FakeProbe : IHostProbe
{
    public string? Uptime { get; set; } = "350735.47 234388.90\n";
    public string? Load { get; set; } = "0.20 0.18 0.12 1/405 9999\n";
    public string? Memory { get; set; } = "MemTotal:       16384000 kB\nMemFree:         1000000 kB\nMemAvailable:    8192000 kB\n";
    public Dictionary<string, DiskUsage> Disks { get; } = new() { ["/srv/data"] = new DiskUsage(1_000_000, 250_000) };

    public string? ReadUptime() => Uptime;

    public string? ReadLoadAverage() => Load;

    public string? ReadMemoryInfo() => Memory;

    public DiskUsage? ReadDisk(string mount) => Disks.GetValueOrDefault(mount);
}

internal sealed class InMemoryStore : IIdempotencyStore
{
    public Dictionary<string, StoredAction> Entries { get; } = [];

    public StoredAction? Get(string key) => Entries.GetValueOrDefault(key);

    public void Begin(string key) => Entries[key] = new StoredAction(null);

    public void Complete(string key, NodeResult result) => Entries[key] = new StoredAction(result);
}

internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal static class Samples
{
    public static readonly DateTimeOffset Now = new(2026, 12, 24, 10, 30, 0, TimeSpan.Zero);

    public const string Unit = "media-sync.service";

    public static NodePolicy Policy(string unit = Unit) => new(
        "3",
        [new PolicyEntry("service-state", new() { ["unit"] = unit }), new PolicyEntry("uptime", new()), new PolicyEntry("load", new()),
         new PolicyEntry("memory", new()), new PolicyEntry("disk", new() { ["mount"] = "/srv/data" })],
        [new PolicyEntry("restart-service", new() { ["unit"] = unit })]);

    public static PolicyState State(string unit = Unit) => new(Policy(unit), new PolicyInfo("3", new string('a', 64)));

    public static NodeRequest Request(string capability, Dictionary<string, string>? args = null, string key = "key-1") =>
        new("req-" + key, key, capability, args ?? new());

    public static ResultReporter Reporter(NodeMetrics? metrics = null) =>
        new("node-a", new FixedClock(Now), metrics ?? new NodeMetrics(), NullLogger.Instance);
}
