using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class ConfirmTelegramIdentityHandler(IDomusMindDbContext db, TelegramAccess access,
    TimeProvider clock) : ICommandHandler<ConfirmTelegramIdentityCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(ConfirmTelegramIdentityCommand command, CancellationToken ct)
    {
        var person = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var challenge = await db.Set<TelegramBindingChallengeRecord>().SingleOrDefaultAsync(
            x => x.Id == command.ChallengeId && x.FamilyId == command.FamilyId
                && x.UserId == command.UserId, ct)
            ?? throw new TelegramOperationException("challenge_unavailable");
        if (challenge.IsClosed || challenge.ExpiresAtUtc <= now
            || challenge.ObservedAtUtc is null || challenge.ObservedTelegramUserId is not > 0)
            throw new TelegramOperationException("challenge_unavailable");
        var pairing = await db.Set<TelegramPairingRecord>().SingleOrDefaultAsync(
            x => x.Id == challenge.PairingId && x.State != "Revoked", ct)
            ?? throw new TelegramOperationException("not_paired");
        var binding = new TelegramIdentityBindingRecord { Id = Guid.NewGuid(), PairingId = pairing.Id,
            FamilyId = command.FamilyId, UserId = command.UserId, PersonId = person.PersonId,
            BotId = pairing.BotId, TelegramUserId = challenge.ObservedTelegramUserId.Value, ProvedAtUtc = now };
        db.Set<TelegramIdentityBindingRecord>().Add(binding);
        foreach (var audit in await db.Set<TelegramSecurityAuditRecord>().Where(x => x.PairingId == pairing.Id
                     && x.ActorUserId == command.UserId && x.Action == "challenge_issued"
                     && x.AtUtc == challenge.CreatedAtUtc && x.BindingId == null).ToListAsync(ct))
            audit.BindingId = binding.Id;
        // Remove the nonce hash and observation at confirmation; only the active binding remains.
        challenge.IsClosed = true; challenge.Revision++;
        db.Set<TelegramBindingChallengeRecord>().Remove(challenge);
        TelegramAccess.Pause(pairing, "audience_reconciliation_required");
        TelegramAccess.Audit(db, pairing.Id, command.UserId, "identity_confirmed", now, binding.Id);
        if (challenge.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime)
            throw new TelegramOperationException("challenge_unavailable");
        await TelegramAccess.SaveAsync(db, ct);
        return new(binding.Id, "Bound");
    }
}
