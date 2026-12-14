using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record PreparedTelegramIdentityObservation(Guid ChallengeId, long ChallengeRevision,
    Guid PairingId, long PairingRevision, Guid FamilyId, Guid UserId, long BotId, long ChatId,
    long TelegramUserId, long UpdateId, DateTime ValidatedAtUtc);

// External evidence is gathered before the ingress opens its short fenced checkpoint transaction.
public sealed class TelegramIdentityObservationPolicy(IDomusMindDbContext db, TelegramAccess access,
    ITelegramBotApi bot, ITelegramPairingInvalidator invalidator, TimeProvider clock)
{
    public async Task<PreparedTelegramIdentityObservation?> PrepareAsync(ObserveTelegramIdentityCommand command, CancellationToken ct)
    {
        if (!bot.Enabled || !command.IsOriginalText || command.IsBot || command.IsForwarded
            || command.IsAnonymous || command.TelegramUserId <= 0 || string.IsNullOrEmpty(command.Nonce)
            || command.Nonce.Length != 43
            || command.Nonce.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_')) return null;
        var hash = BeginTelegramIdentityHandler.Hash(command.Nonce);
        var now = clock.GetUtcNow().UtcDateTime;
        var challenge = await db.Set<TelegramBindingChallengeRecord>().AsNoTracking().SingleOrDefaultAsync(
            x => x.NonceHash == hash && !x.IsClosed && x.ExpiresAtUtc > now, ct);
        if (challenge is null) return null;
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(
            x => x.Id == challenge.PairingId && x.State != "Revoked", ct);
        if (pairing is null || pairing.BotId != command.BotId || pairing.ChatId != command.ChatId) return null;
        if (challenge.ObservedAtUtc is not null)
            return challenge.ObservedUpdateId == command.UpdateId && challenge.ObservedTelegramUserId == command.TelegramUserId
                ? Prepared(challenge, pairing, command) : null;
        try { await access.RequireMemberAsync(challenge.FamilyId, challenge.UserId, ct); }
        catch (UnauthorizedAccessException)
        { await invalidator.PauseAsync(pairing.Id, "authorization_revoked", ct); return null; }
        var me = await bot.GetMeAsync(ct);
        var chat = await bot.GetChatAsync(command.ChatId, ct);
        if (me.Id != pairing.BotId || chat.Id != pairing.ChatId || !chat.IsClosedGroup)
        { await invalidator.PauseAsync(pairing.Id, "destination_changed", ct); return null; }
        var member = await bot.GetMemberAsync(command.ChatId, command.BotId, ct);
        if (member.UserId != command.BotId || !member.IsBot || !member.IsAdministrator)
        { await invalidator.PauseAsync(pairing.Id, "bot_administrator_required", ct); return null; }
        var human = await bot.GetMemberAsync(command.ChatId, command.TelegramUserId, ct);
        if (human.UserId != command.TelegramUserId || human.IsBot || !human.IsPresent)
        { await invalidator.PauseAsync(pairing.Id, "membership_changed", ct); return null; }
        if (challenge.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime) return null;
        try { await access.RequireMemberAsync(challenge.FamilyId, challenge.UserId, ct); }
        catch (UnauthorizedAccessException)
        { await invalidator.PauseAsync(pairing.Id, "authorization_revoked", ct); return null; }
        return Prepared(challenge, pairing, command);
    }

    private PreparedTelegramIdentityObservation Prepared(TelegramBindingChallengeRecord challenge,
        TelegramPairingRecord pairing, ObserveTelegramIdentityCommand command) => new(challenge.Id,
            challenge.Revision, pairing.Id, pairing.Revision, challenge.FamilyId, challenge.UserId,
            command.BotId, command.ChatId, command.TelegramUserId, command.UpdateId, clock.GetUtcNow().UtcDateTime);

    public async Task<bool> CommitAsync(PreparedTelegramIdentityObservation observation, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        if (!bot.Enabled || observation.ValidatedAtUtc > now || observation.ValidatedAtUtc < now.AddSeconds(-30)) return false;
        var challenge = await db.Set<TelegramBindingChallengeRecord>().SingleOrDefaultAsync(x => x.Id == observation.ChallengeId
            && !x.IsClosed && x.ExpiresAtUtc > now && x.FamilyId == observation.FamilyId && x.UserId == observation.UserId, ct);
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == observation.PairingId
            && x.State != "Revoked" && x.BotId == observation.BotId && x.ChatId == observation.ChatId, ct);
        if (challenge is null || pairing is null || challenge.PairingId != pairing.Id) return false;
        try { await access.RequireMemberAsync(challenge.FamilyId, challenge.UserId, ct); }
        catch (UnauthorizedAccessException) { return false; }
        if (challenge.ObservedAtUtc is not null)
            return challenge.ObservedUpdateId == observation.UpdateId && challenge.ObservedTelegramUserId == observation.TelegramUserId;
        if (challenge.Revision != observation.ChallengeRevision || pairing.Revision != observation.PairingRevision) return false;
        challenge.ObservedTelegramUserId = observation.TelegramUserId;
        challenge.ObservedUpdateId = observation.UpdateId;
        challenge.ObservedAtUtc = now; challenge.Revision++;
        try { await db.SaveChangesAsync(ct); return true; }
        catch (DbUpdateConcurrencyException) { return false; }
    }
}
