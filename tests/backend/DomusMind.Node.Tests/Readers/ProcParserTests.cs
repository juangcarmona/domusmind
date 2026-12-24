using DomusMind.Node.Readers;

namespace DomusMind.Node.Tests.Readers;

public sealed class ProcParserTests
{
    [Fact]
    public void Uptime_is_read_from_the_first_field()
    {
        var values = ProcParsers.ParseUptime("350735.47 234388.90\n");

        values.Should().NotBeNull();
        values!["uptimeSeconds"].Should().Be("350735.47");
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a number\n")]
    [InlineData("-5.0 3.0\n")]
    public void Malformed_uptime_gives_nothing(string text) => ProcParsers.ParseUptime(text).Should().BeNull();

    [Fact]
    public void Load_reads_the_three_averages()
    {
        var values = ProcParsers.ParseLoad("0.20 0.18 0.12 1/405 9999\n");

        values.Should().Equal(new Dictionary<string, string> { ["load1"] = "0.20", ["load5"] = "0.18", ["load15"] = "0.12" });
    }

    [Theory]
    [InlineData("")]
    [InlineData("0.20 0.18\n")]
    [InlineData("a b c d e\n")]
    public void Malformed_load_gives_nothing(string text) => ProcParsers.ParseLoad(text).Should().BeNull();

    [Fact]
    public void Memory_reports_total_and_available_in_bytes()
    {
        var text = "MemTotal:       16384000 kB\nMemFree:         1000000 kB\nMemAvailable:    8192000 kB\nSwapTotal:             0 kB\n";

        var values = ProcParsers.ParseMemory(text);

        values.Should().Equal(new Dictionary<string, string>
        {
            ["totalBytes"] = (16384000L * 1024).ToString(),
            ["availableBytes"] = (8192000L * 1024).ToString()
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData("MemTotal: 100 kB\n")]
    [InlineData("MemTotal: lots kB\nMemAvailable: 5 kB\n")]
    public void Malformed_or_incomplete_memory_gives_nothing(string text) => ProcParsers.ParseMemory(text).Should().BeNull();
}

public sealed class ProcHostProbeTests
{
    [Fact]
    public void The_real_probe_reads_proc_and_a_mount_on_linux()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        var probe = new ProcHostProbe();

        ProcParsers.ParseUptime(probe.ReadUptime()!).Should().NotBeNull();
        ProcParsers.ParseLoad(probe.ReadLoadAverage()!).Should().NotBeNull();
        ProcParsers.ParseMemory(probe.ReadMemoryInfo()!).Should().NotBeNull();
        probe.ReadDisk("/")!.TotalBytes.Should().BeGreaterThan(0);
        probe.ReadDisk("/no/such/mount").Should().BeNull();
    }
}

public sealed class SystemctlUnitControlTests
{
    [Fact]
    public async Task A_missing_executable_throws_so_the_runners_report_unknown_not_success()
    {
        var control = new DomusMind.Node.Actions.SystemctlUnitControl("/nonexistent/systemctl");

        var act = () => control.RestartAsync("media-sync.service", default);

        await act.Should().ThrowAsync<System.ComponentModel.Win32Exception>();
    }

    [Fact]
    public async Task An_invalid_unit_never_starts_a_process()
    {
        var control = new DomusMind.Node.Actions.SystemctlUnitControl("/nonexistent/systemctl");

        var act = () => control.RestartAsync("x.service; reboot", default);

        await act.Should().ThrowAsync<ArgumentException>();
    }
}
