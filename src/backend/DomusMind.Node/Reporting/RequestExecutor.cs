using DomusMind.Node.Actions;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Readers;
using DomusMind.Node.Recipes;

namespace DomusMind.Node.Reporting;

/// <summary>Takes one request through guard and run. Called by the poller.</summary>
public sealed class RequestExecutor(ReadingRunner readings, ActionRunner actions, RecipeRunner recipes) : IRequestHandler
{
    public Task<NodeResult> ExecuteAsync(NodeRequest request, PolicyState policy, CancellationToken cancellationToken) =>
        RecipeRunner.Handles(request.CapabilityId) ? recipes.RunAsync(request, policy, cancellationToken)
        : NodeCatalogue.IsAction(request.CapabilityId)
            ? actions.RunAsync(request, policy, cancellationToken)
            : readings.ReadAsync(request, policy, cancellationToken);
}
