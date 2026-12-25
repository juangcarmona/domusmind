using System.Globalization;
using DomusMind.Modules.Platform.Persistence;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>One local calendar slot of a daily schedule. <see cref="DueAt"/> is the first instant the local time occurs, or the moment the clock would have shown it when it never does.</summary>
internal sealed record TriggerSlot(DateOnly LocalDate, DateTimeOffset DueAt, string? Skipped)
{
    public string Key => $"s:{LocalDate:yyyy-MM-dd}";
}

/// <summary>
/// Local-time rules of a daily schedule (BR-TRIGGER-IS-NOT-PUBLICATION): a repeated local time is one slot at its first
/// instant, a nonexistent one is a skipped slot, and the zone is always named, never inferred from the server.
/// </summary>
internal static class TriggerTiming
{
    public static bool TryParseAt(string? text, out TimeOnly at) =>
        TimeOnly.TryParseExact(text, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out at);

    public static bool TryZone(string? id, out TimeZoneInfo zone)
    {
        zone = TimeZoneInfo.Utc;
        if (string.IsNullOrWhiteSpace(id) || id.Length > 128) return false;
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(id, out var found) || !found.HasIanaId) return false;
        zone = found;
        return true;
    }

    public static TriggerSlot SlotFor(DateOnly date, TimeOnly at, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(at, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(local))
        {
            // The clock jumps over this time: the slot exists only to be recorded as skipped.
            var before = zone.GetUtcOffset(local.AddHours(-4));
            return new TriggerSlot(date, new DateTimeOffset(local, before).ToUniversalTime(), OccurrenceCauses.NonexistentLocalTime);
        }

        var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
        return new TriggerSlot(date, new DateTimeOffset(local, offset).ToUniversalTime(), null);
    }

    /// <summary>The slots a preview shows: the next <paramref name="count"/> after <paramref name="now"/>. Nothing is stored.</summary>
    public static IReadOnlyList<TriggerSlot> Next(TimeOnly at, TimeZoneInfo zone, DateTimeOffset now, int count)
    {
        var slots = new List<TriggerSlot>();
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime).AddDays(-1);
        for (var step = 0; slots.Count < count && step < 400; step++, date = date.AddDays(1))
        {
            var slot = SlotFor(date, at, zone);
            if (slot.DueAt > now) slots.Add(slot);
        }

        return slots;
    }

    /// <summary>
    /// The latest slot that is due and not yet handled: after the date fence and after the trigger was enabled. Only the latest
    /// is returned, so a long stop does not replay a backlog.
    /// </summary>
    public static TriggerSlot? LatestDue(TimeOnly at, TimeZoneInfo zone, DateTimeOffset now, DateOnly? fence, DateTimeOffset? enabledAt)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        foreach (var date in new[] { today, today.AddDays(-1) })
        {
            if (fence is { } handled && date <= handled) return null;
            var slot = SlotFor(date, at, zone);
            if (slot.DueAt <= now && enabledAt is { } enabled && slot.DueAt > enabled) return slot;
        }

        return null;
    }
}
