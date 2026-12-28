using DomusMind.Node.Polling;

namespace DomusMind.Node.Tests.Polling;

public sealed class BackoffTests
{
    private static readonly TimeSpan Base = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan Cap = TimeSpan.FromSeconds(60);

    [Fact]
    public void The_ceiling_doubles_with_each_failure_and_stops_at_the_cap()
    {
        var backoff = new Backoff(Base, Cap, () => 1.0);

        backoff.Next(1).Should().Be(TimeSpan.FromSeconds(2));
        backoff.Next(2).Should().Be(TimeSpan.FromSeconds(4));
        backoff.Next(5).Should().Be(TimeSpan.FromSeconds(32));
        backoff.Next(6).Should().Be(Cap);
        backoff.Next(500).Should().Be(Cap);
    }

    [Fact]
    public void Jitter_spreads_the_delay_between_half_and_all_of_the_ceiling()
    {
        new Backoff(Base, Cap, () => 0.0).Next(3).Should().Be(TimeSpan.FromSeconds(4));
        new Backoff(Base, Cap, () => 1.0).Next(3).Should().Be(TimeSpan.FromSeconds(8));
        new Backoff(Base, Cap, () => 0.5).Next(3).Should().Be(TimeSpan.FromSeconds(6));
    }

    [Fact]
    public void No_failures_means_no_delay()
    {
        new Backoff(Base, Cap, () => 0.5).Next(0).Should().Be(TimeSpan.Zero);
    }
}
