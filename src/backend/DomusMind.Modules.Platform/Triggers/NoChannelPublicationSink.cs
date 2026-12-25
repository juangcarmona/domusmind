using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>
/// The default sink. The product documents define no delivery channel for work triggers (family publications to Telegram keep
/// their own rule), so nothing is sent and the occurrence says that no channel is configured. A deployment that defines a
/// channel registers its own <see cref="IPublicationSink"/>.
/// </summary>
internal sealed class NoChannelPublicationSink : IPublicationSink
{
    public Task<DeliveryReport> SendAsync(Guid householdId, string deliveryKey, string text, CancellationToken cancellationToken) =>
        Task.FromResult(new DeliveryReport(DeliveryOutcome.Failed, "no_channel"));

    public Task<DeliveryCheck> CheckAsync(Guid householdId, string deliveryKey, CancellationToken cancellationToken) =>
        Task.FromResult(DeliveryCheck.NotDelivered);
}
