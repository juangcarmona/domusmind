using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class RevokeTelegramIdentityHandler(IDomusMindDbContext db, TelegramAccess access,
    TimeProvider clock) : ICommandHandler<RevokeTelegramIdentityCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(RevokeTelegramIdentityCommand command, CancellationToken ct)
    {
        await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var binding = await db.Set<TelegramIdentityBindingRecord>().SingleOrDefaultAsync(
            x => x.FamilyId == command.FamilyId && x.UserId == command.UserId && x.RevokedAtUtc == null, ct)
            ?? throw new TelegramOperationException("identity_not_bound");
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync(x => x.Id == binding.PairingId, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        binding.RevokedAtUtc = now; binding.Revision++;
        TelegramAccess.Pause(pairing, "identity_revoked");
        foreach (var challenge in await db.Set<TelegramBindingChallengeRecord>()
                     .Where(x => x.PairingId == pairing.Id && x.UserId == command.UserId).ToListAsync(ct))
            db.Set<TelegramBindingChallengeRecord>().Remove(challenge);
        TelegramAccess.Audit(db, pairing.Id, command.UserId, "identity_revoked", now, binding.Id);
        await TelegramAccess.SaveAsync(db, ct);
        return new(binding.Id, "Revoked");
    }
}
