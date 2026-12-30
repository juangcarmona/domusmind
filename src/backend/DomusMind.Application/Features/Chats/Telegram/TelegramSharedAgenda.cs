using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Modules.Family.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramSharedAgenda(IDomusMindDbContext db, IHouseholdReader household)
{
    public static readonly TimeOnly QuietStart = new(22, 0);
    public static readonly TimeOnly QuietEnd = new(8, 0);
    public const string Resources = "[\"*\"]";
    public const string Capabilities = "[\"Agenda\",\"Tasks\",\"Lists\",\"Areas\",\"Assets\"]";
    public static bool IsHouseholdReadScope(IReadOnlyCollection<string> capabilities) =>
        capabilities.Count == TelegramReadScope.HouseholdCapabilities.Length && TelegramReadScope.HouseholdCapabilities.All(capabilities.Contains);

    public Task<TelegramPairingRecord?> PairingAsync(Guid familyId, CancellationToken ct) =>
        db.Set<TelegramPairingRecord>().AsNoTracking()
            .SingleOrDefaultAsync(pairing => pairing.FamilyId == familyId && pairing.State != "Revoked", ct);

    public Task<TelegramReadGrantRecord?> GrantAsync(Guid pairingId, CancellationToken ct) =>
        db.Set<TelegramReadGrantRecord>().SingleOrDefaultAsync(grant => grant.PairingId == pairingId
            && grant.RevokedAtUtc == null && grant.ExpiresAtUtc == null, ct);

    public Task<TelegramPublicationJobRecord?> JobAsync(Guid pairingId, CancellationToken ct) =>
        db.Set<TelegramPublicationJobRecord>().SingleOrDefaultAsync(job => job.PairingId == pairingId
            && job.IsSharedAgendaSchedule, ct);

    public async Task<string?> TimeZoneAsync(Guid familyId, CancellationToken ct) =>
        (await household.GetSettingsAsync(familyId, ct))?.TimeZoneId;

    public static bool ConsentMatches(TelegramReadGrantRecord grant, TelegramPairingRecord pairing,
        string? zone, string disclosure) =>
        pairing.State == "Verified" && grant.PairingGeneration == pairing.Generation
        && grant.ReadTimeZone == zone && grant.DisclosedRouteRevision == disclosure
        && TelegramReadScope.Parse(grant) is { } scope && IsHouseholdReadScope(scope.Capabilities);
}
