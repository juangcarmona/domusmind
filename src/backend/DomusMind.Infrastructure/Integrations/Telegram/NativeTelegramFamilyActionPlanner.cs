using System.Text.Json;
using System.Text.Json.Serialization;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed class NativeTelegramFamilyActionPlanner(ITelegramPlanningWork work) : ITelegramFamilyActionPlanner
{
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
    };

    public async Task<TelegramFamilyIntent> PlanAsync(TelegramFamilyActionInput input, CancellationToken ct)
    {
        if (!TelegramFamilyIntentParser.BoundedText(input.Text, 2048) || input.Locale != "es"
            || input.AllowedIntents.Count is < 1 or > 4
            || input.AllowedIntents.Any(intent => intent is not ("agenda.create" or "shopping.create" or "shopping.add" or "shopping.purchase")))
            return new TelegramFamilyIntent.Unavailable();

        var scope = new TelegramPlanningScope(input.TurnId, input.HouseholdId, input.PairingId);
        var request = new TelegramPlanningInput(scope, input.Text, input.HouseholdDate, input.AllowedIntents, input.HasCurrentShoppingList);
        var reply = await work.InterpretWithFactsAsync(request, ct);
        if (reply is null) return new TelegramFamilyIntent.Unavailable();
        try
        {
            var intent = ReadReply(input, reply.Plan);
            return intent is TelegramFamilyIntent.CreateSelfAgendaEvent ? intent with { FactEvidence = reply.FactEvidence } : intent;
        }
        catch (JsonException) { return new TelegramFamilyIntent.Unavailable(); }
    }

    private static TelegramFamilyIntent ReadReply(TelegramFamilyActionInput input, string text)
    {
        var reply = JsonSerializer.Deserialize<Reply>(text, Wire);
        if (reply is { Status: "proposed", Kind: { } kind, Reason: null }
            && input.AllowedIntents.Contains(kind, StringComparer.Ordinal))
            return TelegramFamilyIntentParser.ReadProposal(kind, reply.Arguments, input.HasCurrentShoppingList)
                ?? new TelegramFamilyIntent.Unavailable();
        if (reply is { Status: "clarify", Kind: null, Arguments.ValueKind: JsonValueKind.Undefined or JsonValueKind.Null }
            && reply.Reason is "ambiguous_time" or "missing_day" or "missing_subject" or "ambiguous_request" or "missing_list" or "missing_items")
            return new TelegramFamilyIntent.Clarify(reply.Reason);
        return reply is { Status: "unsupported", Kind: null, Reason: null, Arguments.ValueKind: JsonValueKind.Undefined or JsonValueKind.Null }
            ? new TelegramFamilyIntent.Unsupported() : new TelegramFamilyIntent.Unavailable();
    }

    private sealed record Reply(string Status, string? Kind, JsonElement Arguments, string? Reason);
}

internal sealed class TelegramPlanningAuthority(IDomusMindDbContext db, TelegramShoppingAuthority authority, TelegramReadAuthority reads)
    : ITelegramPlanningAuthority
{
    public async Task<Guid?> ResolveFactAudienceAsync(TelegramPlanningScope input, CancellationToken ct)
    {
        if (input.Purpose != TelegramPlanningPurpose.FamilyAction) return null;
        var execution = await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleOrDefaultAsync(row =>
            row.Id == input.ExecutionId && row.PairingId == input.PairingId && row.FamilyId == input.HouseholdId
            && row.State == "Producing" && row.IsFamilyAction && !row.IsFamilyPolicyRequest, ct);
        var proof = execution is null ? null : await authority.CurrentAsync(execution, true, ct);
        return proof is not null && TelegramShoppingAuthority.ConsentIsCurrent(proof.Pairing, familyAction: true)
            ? proof.Binding.UserId : null;
    }

    public async Task<Guid?> ResolveAsync(TelegramPlanningScope input, CancellationToken ct)
    {
        var execution = await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleOrDefaultAsync(row =>
            row.Id == input.ExecutionId && row.PairingId == input.PairingId && row.FamilyId == input.HouseholdId
            && row.State == "Producing", ct);
        if (execution is null) return null;
        if (input.Purpose == TelegramPlanningPurpose.FamilyAction)
            return execution.IsFamilyAction ? (await authority.CurrentAsync(execution, false, ct))?.Binding.UserId : null;

        if (input.Purpose != TelegramPlanningPurpose.HomeRead || execution.IsFamilyAction || execution.IsShoppingAction
            || execution.IsDocumentSearch || execution.JobId is not null || execution.BindingId is null)
            return null;

        var read = await reads.AuthorizeAsync(execution.GrantId, execution.BindingId, ct);
        if (read is not { Grant.AllowInference: true } || read.Grant.Revision != execution.GrantRevision
            || read.Pairing.Id != execution.PairingId || read.Pairing.FamilyId != execution.FamilyId
            || read.Pairing.Generation != execution.PairingGeneration || read.Pairing.EvidenceEpoch != execution.StreamEpoch)
            return null;
        return read.RequesterUserId;
    }
}
