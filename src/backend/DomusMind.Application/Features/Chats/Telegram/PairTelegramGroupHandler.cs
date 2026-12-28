using System.Globalization;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class PairTelegramGroupHandler(IDomusMindDbContext db, TelegramAccess access,
    ITelegramBotApi bot, TimeProvider clock)
    : ICommandHandler<PairTelegramGroupCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(PairTelegramGroupCommand command, CancellationToken ct)
    {
        await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
        if (!bot.Enabled) throw new TelegramOperationException("integration_disabled");
        if (!long.TryParse(command.ChatId, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture,
                out var chatId) || chatId >= 0)
            throw new TelegramOperationException("private_group_required");
        if (await db.Set<TelegramPairingRecord>().AnyAsync(x => x.FamilyId == command.FamilyId
                && x.State != "Revoked", ct))
            throw new TelegramOperationException("already_paired");
        var me = await bot.GetMeAsync(ct);
        var chat = await bot.GetChatAsync(chatId, ct);
        if (chat.Id != chatId || !chat.IsClosedGroup) throw new TelegramOperationException("private_group_required");
        var member = await bot.GetMemberAsync(chatId, me.Id, ct);
        if (member.UserId != me.Id || !member.IsBot || !member.IsPresent)
            throw new TelegramOperationException("bot_membership_required");
        var now = clock.GetUtcNow().UtcDateTime;
        var pairing = new TelegramPairingRecord { Id = Guid.NewGuid(), FamilyId = command.FamilyId,
            BotId = me.Id, BotUsername = me.Username, ChatId = chatId, ChatTitle = chat.Title,
            ManagerUserId = command.UserId, CreatedAtUtc = now,
            Reason = member.IsAdministrator ? "audience_unverified" : "bot_administrator_required" };
        db.Set<TelegramPairingRecord>().Add(pairing);
        TelegramAccess.Audit(db, pairing.Id, command.UserId, "pairing_created", now);
        await TelegramAccess.SaveAsync(db, ct);
        return new(pairing.Id, pairing.State, pairing.Reason);
    }
}
