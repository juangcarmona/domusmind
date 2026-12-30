namespace DomusMind.Modules.ModelGateway.Persistence;

/// <summary>
/// One row of models.model_calls (ADR-0028 decision 5): which endpoint a call used and how it ended. It holds no prompt,
/// no answer and no token, only counts.
/// </summary>
internal sealed class ModelCall
{
    public Guid Id { get; set; }
    public Guid ItemId { get; set; }
    public int Generation { get; set; }
    public string? EndpointName { get; set; }
    public string? EndpointKind { get; set; }
    public bool IsStub { get; set; }
    public string Model { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int? UpstreamStatus { get; set; }
    public int DurationMs { get; set; }
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

internal static class ModelCallStatuses
{
    public const string Ok = "ok";
    public const string ModelUnavailable = "model_unavailable";
    public const string NoAllowedEndpoint = "no_allowed_endpoint";
    public const string BudgetExhausted = "budget_exhausted";
    public const string Cancelled = "cancelled";
}
