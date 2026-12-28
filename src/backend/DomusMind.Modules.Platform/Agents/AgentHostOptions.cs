namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// Credentials of the agents host (ADR-0022 decision 3). Configuration section "Agents". The values come from the
/// deployment (in development, Aspire secret parameters) and are never committed. While any value is missing or the
/// key is shorter than 32 characters the agent API refuses every call.
/// </summary>
internal sealed class AgentHostOptions
{
    public const string Section = "Agents";
    public const int MinimumKeyLength = 32;

    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string WorkTokenKey { get; set; } = string.Empty;

    /// <summary>Life of a client token and of a work token.</summary>
    public TimeSpan TokenLifetime { get; set; } = TimeSpan.FromMinutes(5);

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret) && WorkTokenKey.Length >= MinimumKeyLength;
}
