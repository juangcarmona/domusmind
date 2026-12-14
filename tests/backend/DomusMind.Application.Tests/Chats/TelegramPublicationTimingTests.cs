using DomusMind.Application.Features.Chats.Telegram;

namespace DomusMind.Application.Tests.Chats;

public sealed class TelegramPublicationTimingTests
{
    [Fact]
    public void SpringGapIsSkippedAndAutumnFoldUsesOnlyTheFirstUtcInstant()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");
        Assert.Null(TelegramPublicationTiming.DueUtc(new(2026, 3, 29), new(2, 30), zone));
        Assert.Equal(DateTime.Parse("2026-10-25T00:30:00Z").ToUniversalTime(),
            TelegramPublicationTiming.DueUtc(new(2026, 10, 25), new(2, 30), zone));
        var gap = Job(new(2, 30), DateTime.Parse("2026-03-28T00:00:00Z").ToUniversalTime());
        Assert.Equal("nonexistent_local_time", TelegramPublicationTiming.Due(gap, DateTime.Parse("2026-03-29T01:00:00Z").ToUniversalTime())!.SkipReason);
    }
    [Fact]
    public void ThirtyMinutesIsInclusiveButQuietHoursAreNotDeferred()
    {
        var job = Job(new(9, 0), DateTime.Parse("2026-12-13T00:00:00Z").ToUniversalTime());
        var exact = DateTime.Parse("2026-12-14T08:30:00Z").ToUniversalTime();
        Assert.Null(TelegramPublicationTiming.Due(job, exact)!.SkipReason);
        Assert.Equal("occurrence_expired", TelegramPublicationTiming.Due(job, exact.AddTicks(1))!.SkipReason);
        Assert.True(TelegramPublicationTiming.IsQuiet(new(22, 0), new(22, 0), new(8, 0)));
        Assert.False(TelegramPublicationTiming.IsQuiet(new(8, 0), new(22, 0), new(8, 0)));
        job.AtLocal = new(7, 30); job.QuietStart = new(22, 0); job.QuietEnd = new(8, 0);
        Assert.Equal("quiet_hours", TelegramPublicationTiming.Due(job, DateTime.Parse("2026-12-14T06:30:00Z").ToUniversalTime())!.SkipReason);
    }
    [Fact]
    public void EnablementAndPersistedDateFencePreventCatchupOrSameDayReplayAfterEdits()
    {
        var now = DateTime.Parse("2026-12-14T08:00:00Z").ToUniversalTime();
        var job = Job(new(9, 0), now);
        Assert.Null(TelegramPublicationTiming.Due(job, now));
        job.EnabledAtUtc = now.AddHours(-1); job.LocalDateFence = new(2026, 12, 14);
        job.AtLocal = new(10, 0);
        Assert.Null(TelegramPublicationTiming.Due(job, now.AddHours(1)));
        Assert.Equal(DateTime.Parse("2026-12-15T09:00:00Z").ToUniversalTime(), TelegramPublicationTiming.Next(job, now));
    }
    [Fact]
    public void RetryBackoffHasOneGlobalThreeRetryBudgetAndHonorsServerMinimum()
    {
        Assert.Equal(TimeSpan.FromSeconds(7), TelegramPublicationTiming.RetryDelay(1, 7, 500));
        Assert.Equal(TimeSpan.FromSeconds(8.5), TelegramPublicationTiming.RetryDelay(2, null, 500));
        Assert.Equal(TimeSpan.FromSeconds(31), TelegramPublicationTiming.RetryDelay(3, null, 1000));
        Assert.Throws<ArgumentOutOfRangeException>(() => TelegramPublicationTiming.RetryDelay(4, null, 0));
    }
    private static TelegramPublicationJobRecord Job(TimeOnly at, DateTime enabled) => new()
    { State = "Enabled", Revision = 1, EnabledRevision = 1, AuthorizedByUserId = Guid.NewGuid(), EnabledAtUtc = enabled,
        TimeZoneId = "Europe/Madrid", AtLocal = at, QuietStart = new(4, 0), QuietEnd = new(6, 0) };
}
