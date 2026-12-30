using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record GetTelegramSetupQuery(Guid FamilyId, Guid UserId) : IQuery<TelegramSetupInfo>;
public sealed class GetTelegramSetupHandler(IDomusMindDbContext db, TelegramAccess access, ITelegramBotApi bot,
    ITelegramSetupHints hints, ITelegramStreamEvidence streams)
    : IQueryHandler<GetTelegramSetupQuery, TelegramSetupInfo>
{
    public async Task<TelegramSetupInfo> Handle(GetTelegramSetupQuery q, CancellationToken ct)
    {
        var person = await access.RequireMemberAsync(q.FamilyId, q.UserId, ct);
        if (!bot.Enabled) return new(null, null, null, false, null, "integration_disabled");
        try
        {
            var me = await bot.GetMeAsync(ct); var stream = await streams.ReadAsync(me.Id, ct);
            var pair = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.FamilyId == q.FamilyId && x.State != "Revoked", ct);
            if (pair is not null && pair.BotId != me.Id) return new(me.Username, null, null, false, false, "bot_changed");
            var group = pair is not null ? await FindAsync(pair.ChatId, me.Id, ct) : await SuggestAsync(me.Id, ct);
            var admin = group?.Administrator;
            var problem = admin == false ? "bot_administrator_required" : !stream.IsContinuous ? "stream_unavailable" : null;
            return pair is null && person.IsManager && group is { } found
                ? new(me.Username, TelegramAccess.Number(found.Id), found.Title, stream.IsContinuous, admin, problem)
                : new(me.Username, null, null, stream.IsContinuous, admin, problem);
        }
        catch (TelegramTransportUnavailableException)
        { return new(null, null, null, false, null, "telegram_unavailable"); }
    }

    private async Task<Group?> SuggestAsync(long botId, CancellationToken ct)
    {
        long? configured = long.TryParse(hints.SuggestedChatId, out var id) && id < 0 ? id : null;
        foreach (var candidate in new[] { hints.RecentGroup, configured })
        {
            // The bot may have left a group, or a group may have changed its identifier. That is not a failure of Telegram.
            try { if (candidate is { } chat && await FindAsync(chat, botId, ct) is { } group) return group; }
            catch (TelegramTransportUnavailableException) { }
        }
        return null;
    }

    private async Task<Group?> FindAsync(long chatId, long botId, CancellationToken ct)
    {
        var chat = await bot.GetChatAsync(chatId, ct);
        var member = await bot.GetMemberAsync(chatId, botId, ct);
        if (chat.Id != chatId || !chat.IsClosedGroup || member.UserId != botId || !member.IsBot) return null;
        return new(chatId, chat.Title, member.IsAdministrator);
    }

    private sealed record Group(long Id, string Title, bool Administrator);
}
