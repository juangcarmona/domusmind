using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record GetTelegramSetupQuery(Guid FamilyId, Guid UserId) : IQuery<TelegramSetupInfo>;
public sealed class GetTelegramSetupHandler(IDomusMindDbContext db, TelegramAccess access, ITelegramBotApi bot,
    ITelegramSetupHints hints, ITelegramStreamEvidence streams, TelegramResourceOptions resources)
    : IQueryHandler<GetTelegramSetupQuery, TelegramSetupInfo>
{
    public async Task<TelegramSetupInfo> Handle(GetTelegramSetupQuery q, CancellationToken ct)
    {
        var person = await access.RequireMemberAsync(q.FamilyId, q.UserId, ct);
        var options = person.IsManager ? await resources.ReadAsync(q.FamilyId, ct) : (Array.Empty<TelegramResourceOption>(), false);
        var candidate = person.IsManager ? hints.SuggestedChatId : null;
        if (!bot.Enabled) return new(null, candidate, false, null, "integration_disabled", options.Item1, options.Item2);
        try
        {
            var me = await bot.GetMeAsync(ct); var stream = await streams.ReadAsync(me.Id, ct);
            var pair = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.FamilyId == q.FamilyId && x.State != "Revoked", ct);
            if (pair is not null && pair.BotId != me.Id) return new(me.Username, candidate, false, false, "bot_changed", options.Item1, options.Item2);
            var chatId = pair?.ChatId ?? (long.TryParse(candidate, out var numeric) && numeric < 0 ? numeric : (long?)null);
            bool? admin = null;
            if (chatId is { } chat)
            {
                var destination = await bot.GetChatAsync(chat, ct);
                var member = await bot.GetMemberAsync(chat, me.Id, ct);
                admin = destination.Id == chat && destination.IsClosedGroup && member.UserId == me.Id && member.IsBot && member.IsAdministrator;
            }
            return new(me.Username, candidate, stream.IsContinuous, admin, admin == false ? "bot_administrator_required"
                : !stream.IsContinuous ? "stream_unavailable" : null, options.Item1, options.Item2);
        }
        catch (TelegramTransportUnavailableException)
        { return new(null, candidate, false, null, "telegram_unavailable", options.Item1, options.Item2); }
    }
}
