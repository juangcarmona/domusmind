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
