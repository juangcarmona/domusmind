using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class AttestTelegramAudienceHandler(IDomusMindDbContext db, TelegramAccess access,
    TelegramAudiencePolicy policy, TimeProvider clock)
    : ICommandHandler<AttestTelegramAudienceCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(AttestTelegramAudienceCommand command, CancellationToken ct)
    {
        await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
        var pairing = await db.Set<TelegramPairingRecord>().SingleOrDefaultAsync(
            x => x.FamilyId == command.FamilyId && x.State != "Revoked", ct)
            ?? throw new TelegramOperationException("not_paired");
        pairing.ManagerUserId = command.UserId;
        var result = await policy.EvaluateAsync(pairing, command.BindingIds, ct);
        var roster = command.BindingIds.Distinct().Order().ToArray();
        if (result.Reason is null)
        {
            var previous = JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson) ?? [];
            var bindings = await db.Set<TelegramIdentityBindingRecord>()
                .Where(x => x.PairingId == pairing.Id && x.RevokedAtUtc == null).ToListAsync(ct);
            foreach (var binding in bindings)
            {
                if (!roster.Contains(binding.Id))
                {
                    binding.HistoryStartGeneration = null;
                    binding.AllowEarlierOwnTurns = false;
                }
                else if (!previous.Contains(binding.Id) || pairing.EvidenceEpoch != result.Epoch
                    || binding.HistoryStartGeneration == TelegramIdentityBindingRecord.PendingEntry)
                {
                    binding.HistoryStartGeneration = pairing.Generation + 1;
                    binding.AllowEarlierOwnTurns = false;
                }
                else if (binding.HistoryStartGeneration is null)
                {
                    // A legacy binding proves authorship, not the audience of earlier generations.
                    binding.HistoryStartGeneration = pairing.Generation;
                    binding.AllowEarlierOwnTurns = pairing.State == "Verified" || pairing.Reason == "membership_changed";
                }
            }
        }
        pairing.AttestedBindingIdsJson = JsonSerializer.Serialize(roster);
        pairing.AttestedAtUtc = clock.GetUtcNow().UtcDateTime;
        pairing.EvidenceEpoch = result.Epoch;
        pairing.State = result.Reason is null ? "Verified" : "Paused";
        pairing.Reason = result.Reason;
        pairing.Generation++; pairing.Revision++;
        TelegramAccess.Audit(db, pairing.Id, command.UserId, "audience_attested", pairing.AttestedAtUtc.Value);
        await TelegramAccess.SaveAsync(db, ct);
        return new(pairing.Id, pairing.State, pairing.Reason);
    }
}

public sealed class DisconnectTelegramGroupHandler(IDomusMindDbContext db, TelegramAccess access,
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
        pairing.State = "Revoked"; pairing.RevokedAtUtc = now; pairing.Reason = "disconnected";
        pairing.Generation++; pairing.Revision++;
        var bindings = await db.Set<TelegramIdentityBindingRecord>()
            .Where(x => x.PairingId == pairing.Id && x.RevokedAtUtc == null).ToListAsync(ct);
        if (hasRoster)
        {
            var roster = JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson) ?? [];
            var members = bindings.Where(x => roster.Contains(x.Id)
                && x.HistoryStartGeneration != TelegramIdentityBindingRecord.PendingEntry).Select(x => x.PersonId).ToArray();
            if (members.Length > 0)
                db.Set<TelegramDisconnectedConversation>().Add(new()
                {
                    PairingId = pairing.Id, FamilyId = pairing.FamilyId, Revision = pairing.Revision,
                    DisconnectedAtUtc = now, MemberIds = members, CompleteRoster = members.Length == roster.Length,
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
