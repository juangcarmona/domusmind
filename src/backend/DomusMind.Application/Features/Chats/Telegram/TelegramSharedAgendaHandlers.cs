using System.Globalization;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class GetTelegramSharedAgendaHandler(IDomusMindDbContext db, TelegramAccess access,
    TelegramSharedAgenda agenda, TelegramReadDisclosurePolicy disclosures, TimeProvider clock)
    : IQueryHandler<GetTelegramSharedAgendaQuery, TelegramSharedAgendaSettings>
{
    public async Task<TelegramSharedAgendaSettings> Handle(GetTelegramSharedAgendaQuery query, CancellationToken ct)
    {
        await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        var zone = await agenda.TimeZoneAsync(query.FamilyId, ct);
        var pairing = await agenda.PairingAsync(query.FamilyId, ct);
        if (pairing is null) return new(zone, null, false, null, null, false, null, null, null);

        var grant = await agenda.GrantAsync(pairing.Id, ct);
        var job = await agenda.JobAsync(pairing.Id, ct);
        var current = grant is not null && await agenda.IsCurrentAsync(grant, pairing, zone, await disclosures.ReadAsync(ct), ct);
        var last = job?.LastExecutionId is { } id
            ? await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.JobId == job.Id, ct)
            : null;
        var publishing = current && job is { State: "Enabled" } && job.GrantId == grant!.Id && job.GrantRevision == grant.Revision;
        return new(zone, grant?.Revision, current, job?.Revision, job?.AtLocal.ToString("HH:mm", CultureInfo.InvariantCulture), publishing,
            publishing ? TelegramPublicationTiming.Next(job!, await agenda.QuietHoursAsync(query.FamilyId, ct), clock.GetUtcNow().UtcDateTime) : null, last?.State, last?.Reason);
    }
}
