using System.Globalization;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed record GetTelegramSharedAgendaQuery(Guid FamilyId, Guid UserId)
    : IQuery<TelegramSharedAgendaSettings>;

public sealed class GetTelegramSharedAgendaHandler(IDomusMindDbContext db, TelegramAccess access,
    TelegramSharedAgenda agenda, TelegramReadDisclosurePolicy disclosures, TimeProvider clock)
    : IQueryHandler<GetTelegramSharedAgendaQuery, TelegramSharedAgendaSettings>
{
    public async Task<TelegramSharedAgendaSettings> Handle(GetTelegramSharedAgendaQuery query, CancellationToken ct)
    {
        await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        var zone = await agenda.TimeZoneAsync(query.FamilyId, ct);
        var pairing = await agenda.PairingAsync(query.FamilyId, ct);
        if (pairing is null) return new(zone, null, false, null, null, false, null, null, null, false);

        var grant = await agenda.GrantAsync(pairing.Id, ct);
        var job = await agenda.JobAsync(pairing.Id, ct);
        var current = grant is not null && await agenda.IsCurrentAsync(grant, pairing, zone, await disclosures.ReadAsync(ct), ct);
        var last = job?.LastExecutionId is { } id
            ? await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.JobId == job.Id, ct)
            : null;
        var publishing = current && job is { State: "Enabled" } && job.GrantId == grant!.Id && job.GrantRevision == grant.Revision;
        var quiet = await agenda.QuietHoursAsync(query.FamilyId, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        return new(zone, grant?.Revision, current, job?.Revision, job?.AtLocal.ToString("HH:mm", CultureInfo.InvariantCulture), publishing,
            publishing ? TelegramPublicationTiming.Next(job!, quiet, now) : null, last?.State, last?.Reason,
            publishing && RetryTelegramSummary.IsPossible(job!, last, quiet, now));
    }
}
