using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramAudiencePolicy(IDomusMindDbContext db, TelegramAccess access,
    ITelegramBotApi bot, ITelegramStreamEvidence stream, ITelegramPairingInvalidator invalidator)
{
    public async Task<bool> IsSafeAsync(Guid pairingId, CancellationToken ct)
    {
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == pairingId, ct);
        if (pairing?.State != "Verified" || pairing.AttestedAtUtc is null) return false;
        Guid[] ids;
        try { ids = JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson) ?? []; }
        catch (JsonException) { await invalidator.PauseAsync(pairingId, "audience_unverified", ct); return false; }
        var result = await EvaluateAsync(pairing, ids, ct);
        // A concurrent local save can change only the optimistic fence. Refuse this
        // read or activation, leaving verified authority to the latest committed state.
        if (result.Reason == "authority_changed") return false;
        if (result.Reason is not null)
        {
            await invalidator.PauseAsync(pairingId, result.Reason, ct);
            return false;
        }
        if (result.Epoch != pairing.EvidenceEpoch)
        {
            await invalidator.PauseAsync(pairingId, "stream_changed", ct);
            return false;
        }
        return true;
    }

    public async Task<(string? Reason, long Epoch)> EvaluateAsync(TelegramPairingRecord pairing,
        IReadOnlyList<Guid> bindingIds, CancellationToken ct)
    {
        if (!bot.Enabled || pairing.State == "Revoked") return ("integration_disabled", 0);
        if (bindingIds.Count is < 1 or > 100 || bindingIds.Distinct().Count() != bindingIds.Count)
            return ("roster_invalid", 0);
        try
        {
            await access.RequireManagerAsync(pairing.FamilyId, pairing.ManagerUserId, ct);
            var bindings = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking()
                .Where(x => x.PairingId == pairing.Id && x.RevokedAtUtc == null
                    && bindingIds.Contains(x.Id)).ToListAsync(ct);
            if (bindings.Count != bindingIds.Count) return ("roster_invalid", 0);
            var me = await bot.GetMeAsync(ct);
            var chat = await bot.GetChatAsync(pairing.ChatId, ct);
            if (me.Id != pairing.BotId || chat.Id != pairing.ChatId || !chat.IsClosedGroup)
                return ("destination_changed", 0);
            var botMember = await bot.GetMemberAsync(pairing.ChatId, pairing.BotId, ct);
            if (botMember.UserId != pairing.BotId || !botMember.IsBot || !botMember.IsAdministrator)
                return ("bot_administrator_required", 0);
            var before = await stream.ReadAsync(pairing.BotId, ct);
            if (!before.IsContinuous || before.Epoch <= 0) return ("stream_unverified", 0);
            foreach (var binding in bindings)
            {
                if (binding.FamilyId != pairing.FamilyId || binding.BotId != pairing.BotId)
                    return ("roster_invalid", 0);
                var person = await access.RequireMemberAsync(pairing.FamilyId, binding.UserId, ct);
                if (person.PersonId != binding.PersonId) return ("identity_changed", 0);
                var member = await bot.GetMemberAsync(pairing.ChatId, binding.TelegramUserId, ct);
                if (member.UserId != binding.TelegramUserId || member.IsBot || !member.IsPresent)
                    return ("membership_changed", 0);
            }
            if (await bot.GetMemberCountAsync(pairing.ChatId, ct) != bindings.Count + 1)
                return ("audience_changed", 0);
            var after = await stream.ReadAsync(pairing.BotId, ct);
            if (!after.IsContinuous || after.Epoch != before.Epoch) return ("stream_changed", 0);
            // External checks may take time. Re-read local authority after them, before returning a fence.
            await access.RequireManagerAsync(pairing.FamilyId, pairing.ManagerUserId, ct);
            foreach (var binding in bindings)
            {
                var person = await access.RequireMemberAsync(pairing.FamilyId, binding.UserId, ct);
                if (person.PersonId != binding.PersonId) return ("identity_changed", 0);
            }
            var revision = await db.Set<TelegramPairingRecord>().AsNoTracking()
                .Where(x => x.Id == pairing.Id).Select(x => x.Revision).SingleAsync(ct);
            return revision == pairing.Revision ? (null, after.Epoch) : ("authority_changed", 0);
        }
        catch (UnauthorizedAccessException) { return ("authorization_revoked", 0); }
        catch (TelegramTransportUnavailableException) { return ("transport_unavailable", 0); }
    }
}
