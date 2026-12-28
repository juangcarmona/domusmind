namespace DomusMind.Modules.ModelGateway.Contracts;

/// <summary>
/// What other modules may ask the Model gateway about who answered a work item (ADR-0022 decision 3, ADR-0028 decision 5).
/// The answer comes from the core's own record of its model calls, never from what the agents host reports.
/// </summary>
public interface IModelAnswers
{
    /// <summary>
    /// The endpoint of the last successful model call of this item and lease generation, or null when the core recorded none.
    /// </summary>
    Task<ModelAnswerOrigin?> LastAnswerAsync(Guid itemId, int generation, CancellationToken cancellationToken);
}

/// <summary>The configured endpoint that answered and whether it was a development stub.</summary>
public sealed record ModelAnswerOrigin(string Endpoint, bool IsStub);
