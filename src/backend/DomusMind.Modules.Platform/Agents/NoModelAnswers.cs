using DomusMind.Modules.ModelGateway.Contracts;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Default when the Model gateway module is not composed: no model call is recorded, so no origin is claimed.</summary>
internal sealed class NoModelAnswers : IModelAnswers
{
    public Task<ModelAnswerOrigin?> LastAnswerAsync(Guid itemId, int generation, CancellationToken cancellationToken) =>
        Task.FromResult<ModelAnswerOrigin?>(null);
}
