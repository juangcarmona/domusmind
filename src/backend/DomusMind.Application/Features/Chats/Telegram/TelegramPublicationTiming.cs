namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramPublicationSlot(DateOnly Date, TimeOnly Time, DateTime? DueAtUtc, string? SkipReason);

public static class TelegramPublicationTiming
{
    public static bool IsQuiet(TimeOnly at, TimeOnly start, TimeOnly end) => start == end
        || (start < end ? at >= start && at < end : at >= start || at < end);

    public static DateTime? DueUtc(DateOnly date, TimeOnly time, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(local)) return null;
        if (zone.IsAmbiguousTime(local))
            return new DateTimeOffset(local, zone.GetAmbiguousTimeOffsets(local).Max()).UtcDateTime;
        return TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }

    public static TelegramPublicationSlot? Due(TelegramPublicationJobRecord job, DateTime now)
    {
        if (job.State != "Enabled" || job.EnabledAtUtc is null || job.AuthorizedByUserId is null
            || job.EnabledRevision != job.Revision || !TryZone(job.TimeZoneId, out var zone)) return null;
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(now, DateTimeKind.Utc), zone!);
        var date = DateOnly.FromDateTime(localNow);
        if (job.LocalDateFence >= date) return null;
        var due = DueUtc(date, job.AtLocal, zone!);
        if (due is null)
            return TimeOnly.FromDateTime(localNow) >= job.AtLocal
                ? new(date, job.AtLocal, null, "nonexistent_local_time") : null;
        if (due > now || due <= job.EnabledAtUtc) return null;
        var reason = now > due.Value.AddMinutes(30) ? "occurrence_expired"
            : IsQuiet(job.AtLocal, job.QuietStart, job.QuietEnd)
                || IsQuiet(TimeOnly.FromDateTime(localNow), job.QuietStart, job.QuietEnd) ? "quiet_hours" : null;
        return new(date, job.AtLocal, due, reason);
    }

    public static DateTime? Next(TelegramPublicationJobRecord job, DateTime now)
    {
        if (job.State == "Revoked" || !TryZone(job.TimeZoneId, out var zone)) return null;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(now, DateTimeKind.Utc), zone!));
        var date = job.LocalDateFence is { } fence && fence >= today ? fence.AddDays(1) : today;
        for (var day = 0; day < 370; day++, date = date.AddDays(1))
        {
            var due = DueUtc(date, job.AtLocal, zone!);
            if (due > now && (job.EnabledAtUtc is null || due > job.EnabledAtUtc)
                && !IsQuiet(job.AtLocal, job.QuietStart, job.QuietEnd)) return due;
        }
        return null;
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
