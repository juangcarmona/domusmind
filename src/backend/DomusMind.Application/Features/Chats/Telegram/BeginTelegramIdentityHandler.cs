using System.Security.Cryptography;
using System.Text;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class BeginTelegramIdentityHandler(IDomusMindDbContext db, TelegramAccess access,
    ITelegramBotApi bot, TimeProvider clock)
    : ICommandHandler<BeginTelegramIdentityCommand, TelegramChallengeIssued>
{
    public async Task<TelegramChallengeIssued> Handle(BeginTelegramIdentityCommand command, CancellationToken ct)
    {
        await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var pairing = await db.Set<TelegramPairingRecord>().SingleOrDefaultAsync(
            x => x.FamilyId == command.FamilyId && x.State != "Revoked", ct)
            ?? throw new TelegramOperationException("not_paired");
        var now = clock.GetUtcNow().UtcDateTime;
        if (await db.Set<TelegramIdentityBindingRecord>().AnyAsync(x => x.PairingId == pairing.Id
                && x.UserId == command.UserId && x.RevokedAtUtc == null, ct))
            throw new TelegramOperationException("identity_already_bound");
        if (await db.Set<TelegramSecurityAuditRecord>().CountAsync(x => x.PairingId == pairing.Id
                && x.ActorUserId == command.UserId && x.Action == "challenge_issued"
                && x.AtUtc > now.AddHours(-1), ct) >= 5)
            throw new TelegramOperationException("challenge_rate_limited");
        var previous = await db.Set<TelegramBindingChallengeRecord>()
            .Where(x => x.PairingId == pairing.Id && x.UserId == command.UserId && !x.IsClosed).ToListAsync(ct);
        if (previous.Any(x => x.ExpiresAtUtc > now))
            throw new TelegramOperationException("challenge_already_pending");
        foreach (var expired in previous) db.Set<TelegramBindingChallengeRecord>().Remove(expired);
        if (previous.Count > 0) await TelegramAccess.SaveAsync(db, ct);
        var me = await bot.GetMeAsync(ct);
        if (me.Id != pairing.BotId) throw new TelegramOperationException("bot_identity_changed");
        pairing.BotUsername = me.Username; pairing.Revision++;
        var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var challenge = new TelegramBindingChallengeRecord { Id = Guid.NewGuid(), PairingId = pairing.Id,
            FamilyId = command.FamilyId, UserId = command.UserId, CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(10), NonceHash = Hash(nonce) };
        db.Set<TelegramBindingChallengeRecord>().Add(challenge);
        TelegramAccess.Audit(db, pairing.Id, command.UserId, "challenge_issued", now);
        await TelegramAccess.SaveAsync(db, ct);
        return new(challenge.Id, $"/link@{me.Username} {nonce}", challenge.ExpiresAtUtc);
    }

    internal static string Hash(string nonce) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(nonce)));
}
