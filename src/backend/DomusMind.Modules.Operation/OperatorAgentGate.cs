using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Decides whether a call on the agent route group comes from the operator's own agent (BR-MACHINE-CHANGES). It decides from the
/// subject of the validated work token and returns the agent's name, or null for anyone else (ADR-0022 decision 3).
/// </summary>
internal interface IOperatorAgentGate
{
    ValueTask<string?> OperatorAgentAsync(WorkTokenSubject? subject, CancellationToken cancellationToken);
}

/// <summary>
/// The registered gate. The core re-derives the agent principal from the stored item on every call (lease, generation, agent,
/// requesting member, grant); only a live claim whose allowed tools hold <see cref="ToolNames.OperateNodes"/> is the operator's
/// agent. No catalogue agent holds that tool, so the product can only observe until the operator's agent is defined.
/// </summary>
internal sealed class AuthorityOperatorAgentGate(IAgentAuthority authority) : IOperatorAgentGate
{
    public async ValueTask<string?> OperatorAgentAsync(WorkTokenSubject? subject, CancellationToken cancellationToken)
    {
        var derived = await authority.DeriveAsync(subject, cancellationToken);
        return derived.Principal is { } principal && principal.MayUse(ToolNames.OperateNodes) ? principal.Agent : null;
    }
}

internal static class OperatorAgentGateFilter
{
    private const string Item = "operation.agent";

    public const string RefusalMessage = "The product can only observe machines. Changes come only from the operator's own agent.";

    /// <summary>Records the gated agent of the call; used by <see cref="OperationModule"/> after its gate decided.</summary>
    public static void Remember(HttpContext context, string agent) => context.Items[Item] = agent;

    public static IResult Refusal() =>
        Results.Json(new { code = OperationCodes.CanOnlyObserve, message = RefusalMessage }, statusCode: StatusCodes.Status403Forbidden);

    public static string AgentName(HttpContext context) =>
        context.Items.TryGetValue(Item, out var value) && value is string name
            ? name
            : throw new InvalidOperationException("The agent route ran without a gated agent.");
}
