using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed class TelegramPlanningAuthority(IDomusMindDbContext db, TelegramReadAuthority reads,
    TelegramInvocationAdmission admission) : ITelegramPlanningAuthority
{
    public Task<Guid?> ResolveFactAudienceAsync(TelegramPlanningScope input, CancellationToken ct) => ResolveAsync(input, ct);

    public async Task<Guid?> ResolveAsync(TelegramPlanningScope input, CancellationToken ct)
    {
        var execution = await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleOrDefaultAsync(row =>
            row.Id == input.ExecutionId && row.PairingId == input.PairingId && row.FamilyId == input.HouseholdId
            && row.State == "Producing" && !row.IsFamilyAction && !row.IsShoppingAction && !row.IsDocumentSearch
            && row.JobId == null && row.BindingId != null, ct);
        if (execution is null || !await admission.IsCurrentAsync(execution, ct)) return null;
        var read = await reads.AuthorizeAsync(execution.GrantId, execution.BindingId, ct);
        return read is { Grant.AllowInference: true } && read.Grant.Revision == execution.GrantRevision
            && read.Pairing.Id == execution.PairingId && read.Pairing.FamilyId == execution.FamilyId
            && read.Pairing.Generation == execution.PairingGeneration && read.Pairing.EvidenceEpoch == execution.StreamEpoch
            ? read.RequesterUserId : null;
    }
}
