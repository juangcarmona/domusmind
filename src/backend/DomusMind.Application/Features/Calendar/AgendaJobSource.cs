using System.Security.Cryptography;
using System.Text;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Calendar;

/// <summary>
/// The household Agenda as a source a work trigger can watch (issue #452). The record is the household itself, so a trigger of
/// one household can never name another's. The reading is the household's scheduled plans of the next fourteen days; its version
/// is a hash of that text, so any change inside the window is news and a change outside it is not. Cancelled plans are left out.
/// Only titles and times are read; the text is household content and is never logged.
/// </summary>
public sealed class AgendaJobSource(IDomusMindDbContext db, TimeProvider clock) : IJobSource
{
    public const int HorizonDays = 14;
    public const int MaxContentLength = 3500;

    public string Module => "agenda";

    public async Task<JobSourceReading> ReadAsync(Guid householdId, string recordId, CancellationToken cancellationToken)
    {
        if (householdId == Guid.Empty || !Guid.TryParse(recordId, out var record) || record != householdId) return JobSourceReading.NotAllowed;

        var from = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var to = from.AddDays(HorizonDays);
        var family = FamilyId.From(householdId);
        var plans = await db.Set<CalendarEvent>().AsNoTracking()
            .Where(e => e.FamilyId == family && e.Status != EventStatus.Cancelled && e.Time.Date >= from && e.Time.Date < to)
            .ToListAsync(cancellationToken);

        var lines = plans.OrderBy(p => p.Time.Date).ThenBy(p => p.Time.Time).ThenBy(p => p.Title.Value, StringComparer.Ordinal)
            .Select(p => $"{p.Time.Date:yyyy-MM-dd} {(p.Time.Time is { } time ? time.ToString("HH:mm") : "all day")} {p.Title.Value}");
        var content = string.Join('\n', lines);
        if (content.Length > MaxContentLength) content = content[..MaxContentLength];
        var version = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)))[..32];
        return new JobSourceReading(JobSourceStatus.Available, version, content);
    }
}
