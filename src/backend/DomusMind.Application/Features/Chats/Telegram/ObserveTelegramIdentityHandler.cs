using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class ObserveTelegramIdentityHandler(IDomusMindDbContext db, TelegramAccess access, ITelegramBotApi bot,
    ITelegramPairingInvalidator invalidator, TimeProvider clock)
    : ICommandHandler<ObserveTelegramIdentityCommand, bool>
{
    public async Task<bool> Handle(ObserveTelegramIdentityCommand command, CancellationToken ct)
    {
        if (!bot.Enabled || !command.IsOriginalText || command.IsBot || command.IsForwarded
            || command.IsAnonymous || command.TelegramUserId <= 0 || string.IsNullOrEmpty(command.Nonce)
            || command.Nonce.Length != 43
            || command.Nonce.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_')) return false;
        var hash = BeginTelegramIdentityHandler.Hash(command.Nonce);
        var now = clock.GetUtcNow().UtcDateTime;
        var challenge = await db.Set<TelegramBindingChallengeRecord>().SingleOrDefaultAsync(
            x => x.NonceHash == hash && !x.IsClosed && x.ExpiresAtUtc > now, ct);
        if (challenge is null) return false;
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(
            x => x.Id == challenge.PairingId && x.State != "Revoked", ct);
        if (pairing is null || pairing.BotId != command.BotId || pairing.ChatId != command.ChatId) return false;
        if (challenge.ObservedAtUtc is not null)
            return challenge.ObservedUpdateId == command.UpdateId
                && challenge.ObservedTelegramUserId == command.TelegramUserId;
        try { await access.RequireMemberAsync(challenge.FamilyId, challenge.UserId, ct); }
        catch (UnauthorizedAccessException)
        { await invalidator.PauseAsync(pairing.Id, "authorization_revoked", ct); return false; }
        var me = await bot.GetMeAsync(ct);
        var chat = await bot.GetChatAsync(command.ChatId, ct);
        if (me.Id != pairing.BotId || chat.Id != pairing.ChatId || !chat.IsClosedGroup)
        { await invalidator.PauseAsync(pairing.Id, "destination_changed", ct); return false; }
        var member = await bot.GetMemberAsync(command.ChatId, command.BotId, ct);
        if (member.UserId != command.BotId || !member.IsBot || !member.IsAdministrator)
        { await invalidator.PauseAsync(pairing.Id, "bot_administrator_required", ct); return false; }
        var human = await bot.GetMemberAsync(command.ChatId, command.TelegramUserId, ct);
        if (human.UserId != command.TelegramUserId || human.IsBot || !human.IsPresent)
        { await invalidator.PauseAsync(pairing.Id, "membership_changed", ct); return false; }
        if (challenge.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime) return false;
        try { await access.RequireMemberAsync(challenge.FamilyId, challenge.UserId, ct); }
        catch (UnauthorizedAccessException)
        { await invalidator.PauseAsync(pairing.Id, "authorization_revoked", ct); return false; }
        challenge.ObservedTelegramUserId = command.TelegramUserId;
        challenge.ObservedUpdateId = command.UpdateId;
        challenge.ObservedAtUtc = clock.GetUtcNow().UtcDateTime; challenge.Revision++;
        try { await db.SaveChangesAsync(ct); return true; }
        catch (DbUpdateConcurrencyException) { return false; }
    }
}
