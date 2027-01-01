using System.Text.Json;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;

namespace DomusMind.Modules.Platform.Requests;

/// <summary>Rechecks source evidence before displaying or reusing an agent's answer.</summary>
internal sealed class AgentDocumentEvidence(IEnumerable<IAgentDocumentAccess> readers, WorkQueue queue, IListPresenceReader? lists = null)
{
    internal async Task<bool> CanDiscloseAsync(WorkItem root, Guid account, CancellationToken ct, Guid? householdId = null)
    {
        var hasLists = root.ListEvidence is { Length: > 0 } || ChatActions.ReceiptOf(root.Outcome)?.View.ListId is not null;
        var alreadyRead = hasLists && root.Outcome is not null &&
            System.Text.Json.Nodes.JsonNode.Parse(root.Outcome)?["listAnswerRead"]?.GetValue<bool>() == true;
        if (!await IsCurrentAsync(root, account, ct, householdId, alreadyRead)) return false;
        return !hasLists || alreadyRead || await queue.MarkListAnswerReadAsync(root, ct);
    }

    internal async Task<bool> IsCurrentAsync(WorkItem root, Guid account, CancellationToken ct,
        Guid? householdId = null, bool allowDeleted = false)
    {
        if (root.ListEvidence is null) return false;
        var receipt = ChatActions.ReceiptOf(root.Outcome)?.View.ListId;
        if (root.ListEvidence.Length > 0 || receipt.HasValue)
        {
            if (lists is null || (householdId ?? AgentRequestPayload.FamilyIdOf(root.Payload)) is not { } family) return false;
            var ids = receipt is { } id ? root.ListEvidence.Append(id).Distinct().ToArray() : root.ListEvidence;
            if (!await lists.CanReadAllAsync(family, ids, account, ct, allowDeleted)) return false;
        }
        if (!root.DocumentDerived) return true;
        AgentDocumentVersion[]? evidence;
        try
        {
            evidence = JsonSerializer.Deserialize<AgentDocumentVersion[]>(root.DocumentEvidence);
        }
        catch (JsonException)
        {
            return false;
        }
        if (evidence is not { Length: > 0 }) return false;

        foreach (var reader in readers)
            if (await reader.IsCurrentAsync(account, evidence, ct))
                return true;
        return false;
    }

    internal static AgentRequestResponse Withhold(AgentRequestResponse response) =>
        response with { Status = "failed", OutcomeCode = response.DocumentsConsulted ? "document_changed" : "list_changed", Answer = null, AnsweredBy = null, Shopping = null, Plan = null };
}
