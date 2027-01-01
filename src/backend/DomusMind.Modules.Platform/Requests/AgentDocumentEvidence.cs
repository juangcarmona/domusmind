using System.Text.Json;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;

namespace DomusMind.Modules.Platform.Requests;

/// <summary>Rechecks document evidence before displaying or reusing an agent's answer.</summary>
internal sealed class AgentDocumentEvidence(IEnumerable<IAgentDocumentAccess> readers)
{
    internal async Task<bool> IsCurrentAsync(WorkItem root, Guid account, CancellationToken ct)
    {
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
        response with { Status = "failed", OutcomeCode = "document_changed", Answer = null, AnsweredBy = null, Shopping = null };
}
