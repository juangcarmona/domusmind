using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed record AttestTelegramAudienceCommand(Guid FamilyId, Guid UserId, IReadOnlyList<Guid> BindingIds)
    : ICommand<TelegramMutationResult>;

internal sealed class AttestTelegramAudienceHandler(IDomusMindDbContext db, TelegramAccess access,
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
