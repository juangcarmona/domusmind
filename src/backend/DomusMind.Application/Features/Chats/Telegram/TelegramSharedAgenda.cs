using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramSharedAgenda(IDomusMindDbContext db)
{
    public static readonly TimeOnly QuietStart = new(22, 0);
    public static readonly TimeOnly QuietEnd = new(8, 0);
    public const string Resources = "[\"*\"]";
    public const string Capabilities = "[\"Agenda\",\"Lists\",\"Assets\"]";
    public static bool IsHouseholdReadScope(IReadOnlyCollection<string> capabilities) =>
        capabilities.Count == 3 && capabilities.Contains("Agenda") && capabilities.Contains("Lists") && capabilities.Contains("Assets");

    public Task<TelegramPairingRecord?> PairingAsync(Guid familyId, CancellationToken ct) =>
        db.Set<TelegramPairingRecord>().AsNoTracking()
            .SingleOrDefaultAsync(pairing => pairing.FamilyId == familyId && pairing.State != "Revoked", ct);

    public Task<TelegramReadGrantRecord?> GrantAsync(Guid pairingId, CancellationToken ct) =>
        db.Set<TelegramReadGrantRecord>().SingleOrDefaultAsync(grant => grant.PairingId == pairingId
            && grant.RevokedAtUtc == null && grant.ExpiresAtUtc == null, ct);

    public Task<TelegramPublicationJobRecord?> JobAsync(Guid pairingId, CancellationToken ct) =>
        db.Set<TelegramPublicationJobRecord>().SingleOrDefaultAsync(job => job.PairingId == pairingId
            && job.IsSharedAgendaSchedule, ct);

    public Task<string?> TimeZoneAsync(Guid familyId, CancellationToken ct) =>
        db.Set<Domain.Family.Family>().AsNoTracking().Where(family => family.Id == FamilyId.From(familyId))
            .Select(family => family.TimeZoneId).SingleOrDefaultAsync(ct);

    public static bool ConsentMatches(TelegramReadGrantRecord grant, TelegramPairingRecord pairing,
        string? zone, string disclosure) =>
        pairing.State == "Verified" && grant.PairingGeneration == pairing.Generation
        && grant.ReadTimeZone == zone && grant.DisclosedRouteRevision == disclosure
        && TelegramReadScope.Parse(grant) is { } scope && IsHouseholdReadScope(scope.Capabilities);
}
