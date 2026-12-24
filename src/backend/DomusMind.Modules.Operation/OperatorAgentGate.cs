using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Decides whether a call on the agent route group comes from the operator's own agent (BR-MACHINE-CHANGES). It returns the
/// agent's name, or null for anyone else. The real gate derives the agent principal from the claimed work item (ADR-0022
/// decision 3) and arrives with the agents host; until then the registered gate refuses every caller.
/// </summary>
internal interface IOperatorAgentGate
{
    ValueTask<string?> OperatorAgentAsync(HttpContext context, CancellationToken cancellationToken);
}

/// <summary>The default gate: nobody is the operator's agent, so the product can only observe.</summary>
internal sealed class DenyAllOperatorAgentGate : IOperatorAgentGate
{
    public ValueTask<string?> OperatorAgentAsync(HttpContext context, CancellationToken cancellationToken) => ValueTask.FromResult<string?>(null);
}

internal static class OperatorAgentGateFilter
{
    private const string Item = "operation.agent";

    public const string RefusalMessage = "The product can only observe machines. Changes come only from the operator's own agent.";

    /// <summary>Runs the gate before every endpoint of the group; a refused caller reaches no handler.</summary>
    public static RouteGroupBuilder RequireOperatorAgent(this RouteGroupBuilder group) =>
        group.AddEndpointFilter(async (invocation, next) =>
        {
            var http = invocation.HttpContext;
            var gate = http.RequestServices.GetRequiredService<IOperatorAgentGate>();
            var agent = await gate.OperatorAgentAsync(http, http.RequestAborted);
            if (string.IsNullOrWhiteSpace(agent))
            {
                return Results.Json(new { code = OperationCodes.CanOnlyObserve, message = RefusalMessage }, statusCode: StatusCodes.Status403Forbidden);
            }

            http.Items[Item] = agent;
            return await next(invocation);
        });

    public static string AgentName(HttpContext context) =>
        context.Items.TryGetValue(Item, out var value) && value is string name
            ? name
            : throw new InvalidOperationException("The agent route ran without a gated agent.");
}
