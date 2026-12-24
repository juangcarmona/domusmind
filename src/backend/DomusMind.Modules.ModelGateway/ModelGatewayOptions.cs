namespace DomusMind.Modules.ModelGateway;

/// <summary>Configuration section "Models" (ADR-0028 decision 2).</summary>
internal sealed class ModelGatewayOptions
{
    public const string Section = "Models";

    /// <summary>Longest wait for an upstream answer.</summary>
    public TimeSpan UpstreamTimeout { get; set; }
}
