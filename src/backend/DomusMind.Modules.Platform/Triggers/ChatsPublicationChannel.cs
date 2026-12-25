using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>
/// The internal chat as a publication channel: the result goes into the Notices thread of the audience member, written by the
/// agent that ran the job (TERM-NOTICES-THREAD). Chats owns the thread; this channel only asks it through its contract. A host
/// without Chats reports that no channel is configured.
/// </summary>
internal sealed class ChatsPublicationChannel(IChatPublications? chats = null) : IPublicationChannel
{
    public async Task<DeliveryReport> SendAsync(Guid householdId, string deliveryKey, string text, PublicationAudience audience, CancellationToken cancellationToken)
    {
        if (chats is null) return new DeliveryReport(DeliveryOutcome.Failed, "no_channel");
        return await chats.PublishNoticeAsync(new AgentNotice(householdId, audience.RecipientUserId, audience.AgentName, deliveryKey, text), cancellationToken) switch
        {
            NoticeOutcome.Delivered => new DeliveryReport(DeliveryOutcome.Delivered),
            NoticeOutcome.RecipientNotFound => new DeliveryReport(DeliveryOutcome.Failed, "recipient_not_found"),
            _ => new DeliveryReport(DeliveryOutcome.Failed, "text_invalid"),
        };
    }

    public async Task<DeliveryCheck> CheckAsync(Guid householdId, string deliveryKey, PublicationAudience audience, CancellationToken cancellationToken)
    {
        if (chats is null) return DeliveryCheck.NotDelivered;
        return await chats.HasNoticeAsync(householdId, deliveryKey, cancellationToken) ? DeliveryCheck.Delivered : DeliveryCheck.NotDelivered;
    }
}
