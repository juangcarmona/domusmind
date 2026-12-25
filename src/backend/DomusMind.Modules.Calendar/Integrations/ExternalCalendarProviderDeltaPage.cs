namespace DomusMind.Modules.Calendar.Integrations;

/// <summary>
/// A page of delta results from a provider calendar delta query.
/// </summary>
internal sealed record ExternalCalendarProviderDeltaPage(
    IReadOnlyCollection<ExternalCalendarProviderEvent> Events,
    string? NextDeltaToken,
    bool IsLastPage);
