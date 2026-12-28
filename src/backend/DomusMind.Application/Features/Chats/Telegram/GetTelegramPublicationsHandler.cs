using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class GetTelegramPublicationsHandler(IDomusMindDbContext db, TelegramAccess access, TimeProvider clock)
    : IQueryHandler<GetTelegramPublicationsQuery, TelegramPublicationsResponse>
{
    public async Task<TelegramPublicationsResponse> Handle(GetTelegramPublicationsQuery query, CancellationToken ct)
    {
        var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        var jobs = await db.Set<TelegramPublicationJobRecord>().AsNoTracking().Where(x => x.FamilyId == query.FamilyId)
            .OrderBy(x => x.CreatedAtUtc).ToListAsync(ct);
        var ids = jobs.Where(x => x.LastExecutionId is not null).Select(x => x.LastExecutionId!.Value).ToArray();
        var latest = await db.Set<TelegramExecutionRecord>().AsNoTracking().Where(x => ids.Contains(x.Id)
            && x.FamilyId == query.FamilyId).ToDictionaryAsync(x => x.Id, ct);
        return new(member.IsManager, jobs.Select(job =>
        {
            var resources = JsonSerializer.Deserialize<string[]>(job.ResourceIdsJson) ?? [];
            var all = resources.Length == 1 && resources[0] == "*";
            var selected = all ? [] : resources.Where(x => Guid.TryParse(x, out _)).Select(Guid.Parse).ToArray();
            var last = job.LastExecutionId is { } id && latest.TryGetValue(id, out var value) ? value : null;
            return new TelegramPublicationModel(job.Id, job.Name, job.Producer, job.GrantId, all, selected,
                job.TimeZoneId, job.AtLocal.ToString("HH:mm"), job.QuietStart.ToString("HH:mm"), job.QuietEnd.ToString("HH:mm"),
                job.State, job.Reason, job.Revision, TelegramPublicationTiming.Next(job, clock.GetUtcNow().UtcDateTime),
                last?.State == "Cancelled" ? "Skipped" : last?.State, last?.Reason, last?.DueAtUtc ?? last?.ReceivedAtUtc, job.IsSharedAgendaSchedule);
        }).ToArray());
    }
}
