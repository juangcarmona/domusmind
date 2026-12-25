namespace DomusMind.Modules.Operation;

/// <summary>Configuration section "Operation:HomeActions". Defaults are the smallest reversible choices; the product model fixes none of these numbers.</summary>
internal sealed class HomeActionOptions
{
    public const string Section = "Operation:HomeActions";

    /// <summary>How long a shown action can still be confirmed. Aligned with the confirmation lifetime of node changes.</summary>
    public TimeSpan OfferLifetime { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>How many times the device state is read after sending, and how long to wait between reads, before the result is called unknown.</summary>
    public int ReportAttempts { get; set; } = 5;

    public TimeSpan ReportInterval { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>Longest wait for the home to accept the action. A timeout is an unknown result, never a retry.</summary>
    public TimeSpan SendTimeout { get; set; } = TimeSpan.FromSeconds(10);
}
