using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed class TelegramRecurringAgendaAudience(TelegramSharedAgenda agenda, TelegramReadAuthority reads,
    TelegramAccess access, IHouseholdReader members, DomusMindDbContext db, TelegramAudienceContext context)
    : IRecurringAgendaAudience, IRecurringAgendaPublication
{
    public async Task<ReviewedAssignmentAudience?> ReviewAsync(Guid household, Guid requester, CancellationToken ct) =>
        await ReviewScopeAsync(household, requester, ct) is { } scope ? new(scope.Conversation, scope.Recipients) : null;

    public async Task<AgendaAssignmentScope?> ReviewScopeAsync(Guid household, Guid requester, CancellationToken ct) =>
        (await ResolveAsync(household, requester, ct))?.Scope;

    public async Task<string?> ReadAsync(Guid household, Guid requester, string scope, DateOnly day, CancellationToken ct) =>
        await ReadForDeliveryAsync(household, requester, scope, day, ct) is { } reading ? reading.Body : null;

    internal async Task<(AuthorizedTelegramRead Access, string Body)?> ReadForDeliveryAsync(
        Guid household, Guid requester, string scope, DateOnly day, CancellationToken ct)
    {
        if (await ResolveAsync(household, requester, ct) is not { } current || scope != current.Scope.Version)
            return null;
        var projection = await context.ReadAsync(current.Access, new TelegramQuestion("Agenda", day, day, false, false, null,
            PersonalCalendars: TelegramPersonalCalendars.BusyTime), ct);
        if (projection.Truncated) return null;
        if ((await ReviewScopeAsync(household, requester, ct))?.Version != scope) return null;
        return (current.Access, TelegramAnswerText.RenderAgendaDay(projection, byPerson: true));
    }

    private async Task<(AuthorizedTelegramRead Access, AgendaAssignmentScope Scope)?> ResolveAsync(Guid household, Guid requester, CancellationToken ct)
    {
        if (await agenda.PairingAsync(household, ct) is not { State: "Verified" } pairing
            || await agenda.GrantAsync(pairing.Id, ct) is not { } grant
            || await reads.AuthorizeAsync(grant.Id, null, ct) is not { } authorized
            || authorized.Pairing.FamilyId != household || authorized.Pairing.Id != pairing.Id
            || !authorized.Scope.AllSharedResources || !TelegramSharedAgenda.IsHouseholdReadScope(authorized.Scope.Capabilities))
            return null;

        var ids = JsonSerializer.Deserialize<Guid[]>(authorized.Pairing.AttestedBindingIdsJson) ?? [];
        var bindings = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking()
            .Where(item => item.PairingId == pairing.Id && item.FamilyId == household
                && ids.Contains(item.Id) && item.RevokedAtUtc == null)
            .Select(item => item.PersonId).ToArrayAsync(ct);
        var roster = (await members.GetMembersAsync(household, ct) ?? [])
            .Where(person => bindings.Contains(person.Id)).Select(person => person.DisplayName).ToArray();

        try { await access.RequireManagerAsync(household, requester, ct); }
        catch (UnauthorizedAccessException) { return null; }

        if (roster.Length == 0 || roster.Length != ids.Length || !await db.Set<TelegramPairingRecord>().AsNoTracking().AnyAsync(row =>
            row.Id == pairing.Id && row.State == "Verified" && row.Revision == authorized.Pairing.Revision
            && row.Generation == authorized.Pairing.Generation && row.EvidenceEpoch == authorized.Pairing.EvidenceEpoch, ct)
            || !await db.Set<TelegramReadGrantRecord>().AsNoTracking().AnyAsync(row => row.Id == authorized.Grant.Id
                && row.Revision == authorized.Grant.Revision && row.RevokedAtUtc == null, ct))
            return null;
        var job = await agenda.JobAsync(pairing.Id, ct);
        var scopeVersion = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            pairing.Id, pairing.Generation, pairing.ChatId, pairing.BotId,
            GrantId = authorized.Grant.Id, authorized.Grant.DisclosedRouteRevision, Zone = authorized.Scope.TimeZone.Id,
            Bindings = ids.Order().ToArray(),
        }))));
        return (authorized, new(scopeVersion, pairing.Id, authorized.Scope.TimeZone.Id, authorized.Pairing.ChatTitle,
            roster, authorized.Grant.AllowInference, job?.QuietStart ?? TelegramSharedAgenda.QuietStart,
            job?.QuietEnd ?? TelegramSharedAgenda.QuietEnd));
    }
}
