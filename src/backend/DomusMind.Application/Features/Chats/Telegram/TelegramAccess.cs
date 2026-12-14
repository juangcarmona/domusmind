using System.Globalization;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramAccess(IDomusMindDbContext db, IFamilyAuthorizationService authorization,
    IAuthUserRepository users)
{
    public async Task<TelegramMemberAccess> RequireMemberAsync(Guid familyId, Guid userId, CancellationToken ct)
    {
        if (!await authorization.CanAccessFamilyAsync(userId, familyId, ct))
            throw new UnauthorizedAccessException();
        var statuses = await users.GetStatusByIdsAsync([userId], ct);
        if (!statuses.TryGetValue(userId, out var status) || status.IsDisabled)
            throw new UnauthorizedAccessException();
        return await db.Set<Domain.Family.Family>().AsNoTracking()
            .Where(x => x.Id == FamilyId.From(familyId)).SelectMany(x => x.Members)
            .Where(x => x.AuthUserId == userId)
            .Select(x => new TelegramMemberAccess(x.Id.Value, x.IsManager)).SingleOrDefaultAsync(ct)
            ?? throw new UnauthorizedAccessException();
    }

    public async Task<TelegramMemberAccess> RequireManagerAsync(Guid familyId, Guid userId, CancellationToken ct)
    {
        var member = await RequireMemberAsync(familyId, userId, ct);
        if (!member.IsManager) throw new UnauthorizedAccessException();
        return member;
    }

    public static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

    public static TelegramPairingModel Map(TelegramPairingRecord x) => new(x.Id, Number(x.BotId),
        x.BotUsername, Number(x.ChatId), x.ChatTitle, x.State, x.Reason, x.Generation);

    public static void Pause(TelegramPairingRecord pairing, string reason)
    {
        if (pairing.State == "Revoked") return;
        pairing.State = "Paused"; pairing.Reason = reason;
        pairing.Generation++; pairing.Revision++;
    }

    public static void Audit(IDomusMindDbContext db, Guid pairingId, Guid actor, string action,
        DateTime now, Guid? bindingId = null) => db.Set<TelegramSecurityAuditRecord>().Add(new()
        { Id = Guid.NewGuid(), PairingId = pairingId, ActorUserId = actor,
            BindingId = bindingId, Action = action, AtUtc = now });

    public static async Task SaveAsync(IDomusMindDbContext db, CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { throw new TelegramOperationException("concurrent_or_conflicting_change"); }
    }
}

public sealed record TelegramMemberAccess(Guid PersonId, bool IsManager);

public sealed class TelegramOperationException(string code) : Exception("Telegram operation was refused.")
{
    public string Code { get; } = code;
}
