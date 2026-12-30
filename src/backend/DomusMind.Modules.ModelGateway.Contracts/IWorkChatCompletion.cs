using System.Text.Json.Nodes;

namespace DomusMind.Modules.ModelGateway.Contracts;

/// <summary>Accounted completion for work already derived by a trusted core boundary. Never exposed as an unscoped endpoint.</summary>
public interface IWorkChatCompletion
{
    Task<WorkChatCompletionResponse> CompleteAsync(Guid workId, int generation, JsonObject body, CancellationToken cancellationToken);
}

public sealed record WorkChatCompletionResponse(int StatusCode, string Body, string? EndpointName, string? AnsweredBy);
