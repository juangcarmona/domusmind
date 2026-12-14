using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

// No inference or household source queries here. Admission records authority for later re-evaluation.
public sealed class TelegramInvocationAdmission(IDomusMindDbContext db, TelegramAccess access,
    TelegramAudiencePolicy audience, TimeProvider clock)
{
    public async Task<TelegramExecutionRecord?> EvaluateAsync(TelegramOriginalText message,
        long botId, long updateId, long epoch, CancellationToken ct)
    {
        if (!message.IsMention || message.Nonce is not null) return null;
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(
            x => x.BotId == botId && x.ChatId == message.ChatId && x.State == "Verified", ct);
        if (pairing is null) return null;
        var binding = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking().SingleOrDefaultAsync(
            x => x.PairingId == pairing.Id && x.TelegramUserId == message.SenderId && x.RevokedAtUtc == null, ct);
        if (binding is null) return null;
        var now = clock.GetUtcNow().UtcDateTime;
        var grant = await db.Set<TelegramReadGrantRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.PairingId == pairing.Id
            && x.RevokedAtUtc == null && x.ExpiresAtUtc > now && x.PairingGeneration == pairing.Generation, ct);
        if (grant is null || grant.ExpiresAtUtc > grant.CreatedAtUtc.AddDays(30) || grant.CreatedAtUtc > now) return null;
        try
        {
            var capabilities = JsonSerializer.Deserialize<string[]>(grant.CapabilitiesJson);
            if (capabilities is null || capabilities.Length == 0
                || capabilities.Any(x => x is not ("Agenda" or "Tasks" or "Lists" or "Areas"))) return null;
            var member = await access.RequireMemberAsync(pairing.FamilyId, binding.UserId, ct);
            if (member.PersonId != binding.PersonId) return null;
            await access.RequireManagerAsync(pairing.FamilyId, grant.AuthorizerUserId, ct);
            if (!await audience.IsSafeAsync(pairing.Id, ct)) return null;
        }
        catch (UnauthorizedAccessException) { return null; }
        catch (JsonException) { return null; }
        return new TelegramExecutionRecord { Id = Guid.NewGuid(), PairingId = pairing.Id,
            FamilyId = pairing.FamilyId, BotId = botId, UpdateId = updateId, ChatId = pairing.ChatId,
            ReplyToMessageId = message.MessageId, BindingId = binding.Id, GrantId = grant.Id,
            PairingGeneration = pairing.Generation, BindingRevision = binding.Revision, GrantRevision = grant.Revision,
            StreamEpoch = epoch, ReceivedAtUtc = now, BodyExpiresAtUtc = now.AddHours(24) };
    }

    public async Task<bool> IsCurrentAsync(TelegramExecutionRecord execution, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return await db.Set<TelegramPairingRecord>().AnyAsync(x => x.Id == execution.PairingId
                && x.State == "Verified" && x.Generation == execution.PairingGeneration && x.EvidenceEpoch == execution.StreamEpoch, ct)
            && await db.Set<TelegramIdentityBindingRecord>().AnyAsync(x => x.Id == execution.BindingId
                && x.RevokedAtUtc == null && x.Revision == execution.BindingRevision, ct)
            && await db.Set<TelegramReadGrantRecord>().AnyAsync(x => x.Id == execution.GrantId
                && x.RevokedAtUtc == null && x.Revision == execution.GrantRevision && x.ExpiresAtUtc > now, ct);
    }
}
