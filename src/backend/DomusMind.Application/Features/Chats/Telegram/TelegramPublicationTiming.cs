using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramPublicationSlot(DateOnly Date, TimeOnly Time, DateTime? DueAtUtc, DateTime? SendAtUtc, string? SkipReason);

public static class TelegramPublicationTiming
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(30);

    /// <summary>The occurrence that has to be handled now: today's, or yesterday's when it waited for the end of quiet hours.</summary>
    public static TelegramPublicationSlot? Due(TelegramPublicationJobRecord job, QuietHours quiet, DateTime now)
    {
        if (job.State != "Enabled" || job.EnabledAtUtc is null || job.AuthorizedByUserId is null
            || job.EnabledRevision != job.Revision || !TryZone(job.TimeZoneId, out var zone)) return null;
        var localNow = LocalTime.At(now, zone!); var today = DateOnly.FromDateTime(localNow);
        if (job.LocalDateFence >= today) return null;
        if (LocalTime.ToUtc(today, job.AtLocal, zone!) is null && TimeOnly.FromDateTime(localNow) >= job.AtLocal)
            return new(today, job.AtLocal, null, null, "nonexistent_local_time");
        // The newer one first: handling it moves the fence past the older one.
        foreach (var date in new[] { today, today.AddDays(-1) })
        {
            if (job.LocalDateFence >= date || Release(job, date, zone!, quiet, now) is not { } release
                || release.At > now || date < today && !release.Waited) continue;
            return new(date, job.AtLocal, release.DueAtUtc, release.At, now > release.At + Window ? "occurrence_expired"
                : quiet.Contains(TimeOnly.FromDateTime(localNow)) ? "quiet_hours" : null);
        }
        return null;
    }

    public static DateTime? Next(TelegramPublicationJobRecord job, QuietHours quiet, DateTime now)
    {
        if (job.State == "Revoked" || !TryZone(job.TimeZoneId, out var zone)) return null;
        var date = DateOnly.FromDateTime(LocalTime.At(now, zone!)).AddDays(-1);
        for (var day = 0; day < 370; day++, date = date.AddDays(1))
            if (!(job.LocalDateFence >= date) && Release(job, date, zone!, quiet, now) is { } release && release.At > now) return release.At;
        return null;
    }

    /// <summary>
    /// When an occurrence may be sent: at its time, or when quiet hours end if it falls in them. One that quiet hours
    /// reach within its 30 minutes also waits, once they have started.
    /// </summary>
    private static (DateTime DueAtUtc, DateTime At, bool Waited)? Release(TelegramPublicationJobRecord job, DateOnly date,
        TimeZoneInfo zone, QuietHours quiet, DateTime now)
    {
        if (LocalTime.ToUtc(date, job.AtLocal, zone) is not { } due || due <= job.EnabledAtUtc) return null;
        // A retry has 30 minutes from its request, and quiet hours end it.
        if (job.RetryDate == date) return (due, job.RetryRequestedAtUtc!.Value, true);
        var quietFrom = quiet.Contains(job.AtLocal) ? due : LocalTime.Next(due, quiet.Start, zone);
        return quietFrom == due || quietFrom <= due + Window && now >= quietFrom
            ? (due, LocalTime.Next(due, quiet.End, zone), true) : (due, due, false);
    }

    public static bool TryZone(string id, out TimeZoneInfo? zone)
    {
        zone = null;
        if (string.IsNullOrWhiteSpace(id) || id.Length > 128
            || !TimeZoneInfo.TryFindSystemTimeZoneById(id, out var candidate) || !candidate.HasIanaId) return false;
        zone = candidate; return true;
    }

    public static TimeSpan RetryDelay(int retry, int? retryAfterSeconds, int jitterMilliseconds)
    {
        var seconds = retry switch { 1 => 2, 2 => 8, 3 => 30, _ => throw new ArgumentOutOfRangeException(nameof(retry)) };
        var minimum = TimeSpan.FromSeconds(seconds) + TimeSpan.FromMilliseconds(Math.Clamp(jitterMilliseconds, 0, 1000));
        return retryAfterSeconds is > 0 && TimeSpan.FromSeconds(retryAfterSeconds.Value) > minimum
            ? TimeSpan.FromSeconds(retryAfterSeconds.Value) : minimum;
    }
}
