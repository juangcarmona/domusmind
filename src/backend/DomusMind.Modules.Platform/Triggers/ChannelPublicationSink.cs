using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>Dispatches to the approved destination. Private publications retain the existing fan-out.
/// A family group must resolve to one channel, so a registration error cannot send twice.
/// </summary>
internal sealed class ChannelPublicationSink(IEnumerable<IPublicationChannel> channels) : IPublicationSink
{
    public async Task<DeliveryReport> SendAsync(Guid householdId, string deliveryKey, string text, PublicationAudience audience, CancellationToken cancellationToken)
    {
        var selected = ChannelsFor(audience);
        if (IsAmbiguous(audience, selected)) return new DeliveryReport(DeliveryOutcome.Failed, "ambiguous_channel");

        var reports = new List<DeliveryReport>();
        foreach (var channel in selected)
        {
            try
            {
                reports.Add(await channel.SendAsync(householdId, deliveryKey, text, audience, cancellationToken));
            }
            catch (Exception exception)
            {
                // The text may have left before the failure: the outcome is unknown and is checked before any new send.
                reports.Add(new DeliveryReport(DeliveryOutcome.Uncertain, exception is OperationCanceledException ? "interrupted" : "sink_error"));
            }
        }

        if (reports.Count == 0) return new DeliveryReport(DeliveryOutcome.Failed, "no_channel");
        return reports.FirstOrDefault(r => r.Outcome == DeliveryOutcome.Uncertain)
            ?? reports.FirstOrDefault(r => r.Outcome == DeliveryOutcome.Failed)
            ?? new DeliveryReport(DeliveryOutcome.Delivered);
    }

    public async Task<DeliveryCheck> CheckAsync(Guid householdId, string deliveryKey, PublicationAudience audience, CancellationToken cancellationToken)
    {
        var selected = ChannelsFor(audience);
        if (IsAmbiguous(audience, selected)) return DeliveryCheck.Unknown;

        var answers = new List<DeliveryCheck>();
        foreach (var channel in selected) answers.Add(await channel.CheckAsync(householdId, deliveryKey, audience, cancellationToken));
        if (answers.Count == 0) return DeliveryCheck.NotDelivered;
        if (answers.Contains(DeliveryCheck.Unknown)) return DeliveryCheck.Unknown;
        return answers.All(a => a == DeliveryCheck.Delivered) ? DeliveryCheck.Delivered : DeliveryCheck.NotDelivered;
    }

    private IPublicationChannel[] ChannelsFor(PublicationAudience audience) =>
        channels.Where(channel => channel.Destination == audience.Destination).ToArray();

    private static bool IsAmbiguous(PublicationAudience audience, IPublicationChannel[] selected) =>
        audience.Destination != PublicationDestination.Private && selected.Length > 1;
}
