using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>
/// The default sink: it sends one publication to every registered <see cref="IPublicationChannel"/>. Channels are idempotent on the
/// delivery key, so sending again after a partial failure writes nothing twice. The result is the worst outcome: uncertain if any
/// channel is uncertain, otherwise failed if any failed. With no channel nothing is sent and the occurrence says so. A channel is
/// added by registering it; none widens the audience.
/// </summary>
internal sealed class ChannelPublicationSink(IEnumerable<IPublicationChannel> channels) : IPublicationSink
{
    public async Task<DeliveryReport> SendAsync(Guid householdId, string deliveryKey, string text, PublicationAudience audience, CancellationToken cancellationToken)
    {
        var reports = new List<DeliveryReport>();
        foreach (var channel in channels)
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
        var answers = new List<DeliveryCheck>();
        foreach (var channel in channels) answers.Add(await channel.CheckAsync(householdId, deliveryKey, audience, cancellationToken));
        if (answers.Count == 0) return DeliveryCheck.NotDelivered;
        if (answers.Contains(DeliveryCheck.Unknown)) return DeliveryCheck.Unknown;
        return answers.All(a => a == DeliveryCheck.Delivered) ? DeliveryCheck.Delivered : DeliveryCheck.NotDelivered;
    }
}
