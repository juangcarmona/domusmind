using DomusMind.Node.Execution;

namespace DomusMind.Node.Tests.Execution;

public sealed class ExecutionLeaseWindowTests
{
    private sealed class Clock : TimeProvider
    {
        internal long Stamp;
        internal DateTimeOffset Wall = DateTimeOffset.UtcNow;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Stamp;
        public override DateTimeOffset GetUtcNow() => Wall;
    }

    [Fact]
    public void Wall_clock_changes_do_not_extend_the_lease_and_a_late_renewal_never_revives_it()
    {
        var clock = new Clock();
        var window = new ExecutionLeaseWindow(clock, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(15));
        window.IsLive.Should().BeFalse();
        window.TryRenew(TimeSpan.FromSeconds(15)).Should().BeTrue();
        clock.Wall = clock.Wall.AddDays(-1);
        clock.Stamp = 15000;
        window.IsLive.Should().BeFalse();
        window.TryRenew(TimeSpan.FromSeconds(15)).Should().BeFalse();
    }

    [Fact]
    public void Repeated_renewals_never_extend_the_hard_lifetime()
    {
        var clock = new Clock();
        var window = new ExecutionLeaseWindow(clock, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(15));
        for (var i = 0; i < 6; i++)
        {
            clock.Stamp = i * 10000;
            window.TryRenew(TimeSpan.FromSeconds(15)).Should().BeTrue();
        }
        clock.Stamp = 60000;
        window.TryRenew(TimeSpan.FromSeconds(15)).Should().BeFalse();
        window.IsLive.Should().BeFalse();
    }

    [Fact]
    public void An_excessive_grant_is_capped_and_an_invalid_monotonic_clock_refuses_execution()
    {
        var clock = new Clock();
        var window = new ExecutionLeaseWindow(clock, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(15));
        window.TryRenew(TimeSpan.FromHours(1)).Should().BeTrue();
        clock.Stamp = 15000;
        window.IsLive.Should().BeFalse();
        var second = new ExecutionLeaseWindow(clock, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(15));
        second.TryRenew(TimeSpan.FromSeconds(15)).Should().BeTrue();
        clock.Stamp = 14000;
        second.IsLive.Should().BeFalse();
        clock.Stamp = 15000;
        second.TryRenew(TimeSpan.FromSeconds(15)).Should().BeFalse();
    }
}
