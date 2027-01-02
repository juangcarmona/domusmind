using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed record DisconnectTelegramGroupCommand(Guid FamilyId, Guid UserId)
    : ICommand<TelegramMutationResult>;

internal sealed class DisconnectTelegramGroupHandler(IDomusMindDbContext db, TelegramAccess access,
    TimeProvider clock) : ICommandHandler<DisconnectTelegramGroupCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(DisconnectTelegramGroupCommand command, CancellationToken ct)
    {
        await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
        var pairing = await db.Set<TelegramPairingRecord>().SingleOrDefaultAsync(
            x => x.FamilyId == command.FamilyId && x.State != "Revoked", ct)
            ?? throw new TelegramOperationException("not_paired");
        var now = clock.GetUtcNow().UtcDateTime;
        var hasRoster = pairing.State == "Verified" || pairing.State == "Paused"
            && pairing.Reason == "membership_changed" && pairing.AttestedAtUtc.HasValue;
        // A failed attestation clears the epoch. A live audience check can pause the group
        // for the same reason without confirming any of the remaining participants.
        var incomplete = pairing.State == "Paused" && pairing.Reason == "audience_changed"
            && pairing.EvidenceEpoch == 0 && pairing.AttestedAtUtc.HasValue;
        pairing.State = "Revoked"; pairing.RevokedAtUtc = now; pairing.Reason = "disconnected";
        pairing.Generation++; pairing.Revision++;
        var bindings = await db.Set<TelegramIdentityBindingRecord>()
            .Where(x => x.PairingId == pairing.Id && x.RevokedAtUtc == null).ToListAsync(ct);
        if (hasRoster || incomplete)
        {
            var roster = JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson) ?? [];
            var members = bindings.Where(x => roster.Contains(x.Id)
                && x.HistoryStartGeneration != TelegramIdentityBindingRecord.PendingEntry
                && (!incomplete || x.HistoryStartGeneration.HasValue)).Select(x => x.PersonId).ToArray();
            if (members.Length > 0)
                db.Set<TelegramDisconnectedConversation>().Add(new()
                {
                    PairingId = pairing.Id, FamilyId = pairing.FamilyId, Revision = pairing.Revision,
                    DisconnectedAtUtc = now, MemberIds = members, CompleteRoster = !incomplete && members.Length == roster.Length,
                });
        }
        foreach (var binding in bindings)
        { binding.RevokedAtUtc = now; binding.Revision++; }
        foreach (var grant in await db.Set<TelegramReadGrantRecord>()
                     .Where(x => x.PairingId == pairing.Id && x.RevokedAtUtc == null).ToListAsync(ct))
        { grant.RevokedAtUtc = now; grant.Revision++; }
        foreach (var job in await db.Set<TelegramPublicationJobRecord>()
                     .Where(x => x.PairingId == pairing.Id && x.RevokedAtUtc == null).ToListAsync(ct))
        { TelegramPublicationConfiguration.Pause(job, "disconnected"); job.State = "Revoked"; job.RevokedAtUtc = now; }
        foreach (var challenge in await db.Set<TelegramBindingChallengeRecord>()
                     .Where(x => x.PairingId == pairing.Id).ToListAsync(ct))
            db.Set<TelegramBindingChallengeRecord>().Remove(challenge);
        TelegramAccess.Audit(db, pairing.Id, command.UserId, "pairing_revoked", now);
        await TelegramAccess.SaveAsync(db, ct);
        return new(pairing.Id, pairing.State, pairing.Reason);
    }
}
