using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Family.Contracts;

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
        Assert.Equal("nonexistent_local_time", TelegramPublicationTiming.Due(gap, new(new(4, 0), new(6, 0)), DateTime.Parse("2026-03-29T01:00:00Z").ToUniversalTime())!.SkipReason);
    }
    [Fact]
    public void ThirtyMinutesIsInclusive()
    {
        var job = Job(new(9, 0), DateTime.Parse("2026-12-13T00:00:00Z").ToUniversalTime());
        var exact = DateTime.Parse("2026-12-14T08:30:00Z").ToUniversalTime();
        Assert.Null(TelegramPublicationTiming.Due(job, QuietHours.Default, exact)!.SkipReason);
        Assert.Equal("occurrence_expired", TelegramPublicationTiming.Due(job, QuietHours.Default, exact.AddTicks(1))!.SkipReason);
    }
    [Theory]
    [InlineData("07:30", "2026-12-14T06:30:00Z", null)]
    [InlineData("07:30", "2026-12-14T07:00:00Z", "2026-12-14")]
    [InlineData("23:00", "2026-12-14T22:30:00Z", null)]
    [InlineData("23:00", "2026-12-15T06:59:59Z", null)]
    [InlineData("23:00", "2026-12-15T07:00:00Z", "2026-12-14")]
    [InlineData("23:00", "2026-12-15T07:30:01Z", "2026-12-14", "occurrence_expired")]
    [InlineData("21:50", "2026-12-14T20:55:00Z", "2026-12-14")]
    [InlineData("21:50", "2026-12-14T21:05:00Z", null)]
    [InlineData("21:50", "2026-12-15T07:10:00Z", "2026-12-14")]
    [InlineData("21:00", "2026-12-15T07:10:00Z", null)]
    public void QuietHoursMakeAnOccurrenceWaitUntilTheyEnd(string at, string now, string? date, string? skipped = null)
    {
        var job = Job(TimeOnly.Parse(at), Utc("2026-12-13T23:00:00Z"));
        job.LocalDateFence = new(2026, 12, 13);

        var slot = TelegramPublicationTiming.Due(job, QuietHours.Default, Utc(now));

        Assert.Equal((date is null ? null : DateOnly.Parse(date), skipped), (slot?.Date, slot?.SkipReason));
    }
    [Fact]
    public void OnlyTheNewerOfTwoOccurrencesThatAreDueRuns()
    {
        // The manager moved the end of quiet hours after both had started to wait.
        var job = Job(new(7, 30), Utc("2026-12-12T00:00:00Z"));
        job.LocalDateFence = new(2026, 12, 12);
        Assert.Equal(new DateOnly(2026, 12, 14),
            TelegramPublicationTiming.Due(job, new(new(22, 0), new(7, 45)), Utc("2026-12-14T06:50:00Z"))!.Date);
    }
    [Fact]
    public void TheNextTimeIsTheOneAtWhichItIsReallySent()
    {
        var job = Job(new(23, 0), Utc("2026-12-13T23:00:00Z"));
        job.LocalDateFence = new(2026, 12, 13);
        Assert.Equal(Utc("2026-12-15T07:00:00Z"), TelegramPublicationTiming.Next(job, QuietHours.Default, Utc("2026-12-14T12:00:00Z")));
        Assert.Equal(Utc("2026-12-15T07:00:00Z"), TelegramPublicationTiming.Next(job, QuietHours.Default, Utc("2026-12-15T03:00:00Z")));
    }
    private static DateTime Utc(string at) => DateTime.Parse(at).ToUniversalTime();
    [Fact]
    public void EnablementAndPersistedDateFencePreventCatchupOrSameDayReplayAfterEdits()
    {
        var now = DateTime.Parse("2026-12-14T08:00:00Z").ToUniversalTime();
        var job = Job(new(9, 0), now);
        Assert.Null(TelegramPublicationTiming.Due(job, QuietHours.Default, now));
        job.EnabledAtUtc = now.AddHours(-1); job.LocalDateFence = new(2026, 12, 14);
        job.AtLocal = new(10, 0);
        Assert.Null(TelegramPublicationTiming.Due(job, QuietHours.Default, now.AddHours(1)));
        Assert.Equal(DateTime.Parse("2026-12-15T09:00:00Z").ToUniversalTime(), TelegramPublicationTiming.Next(job, QuietHours.Default, now));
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
        TimeZoneId = "Europe/Madrid", AtLocal = at };
}
