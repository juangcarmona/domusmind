namespace DomusMind.Modules.Chats.Contracts;

/// <summary>
/// A result an agent wrote for one household member and a person chose to publish (BR-TRIGGER-IS-NOT-PUBLICATION). The delivery
/// key is stable for one publication, so Chats can recognise a repeat. The text is household content and is never logged.
/// </summary>
public sealed record AgentNotice(Guid HouseholdId, Guid RecipientUserId, string AgentName, string DeliveryKey, string Text);

/// <summary>How a notice ended. A notice already stored under the same key counts as delivered.</summary>
public enum NoticeOutcome
{
    Delivered,
    RecipientNotFound,
    InvalidText,
}

/// <summary>Writes agent notices into a member's Notices thread (TERM-NOTICES-THREAD); implemented by Chats, which owns the thread.</summary>
public interface IChatPublications
{
    /// <summary>Writes the notice into the Notices thread of the recipient, creating that thread the first time. Repeating a delivery key writes nothing more.</summary>
    Task<NoticeOutcome> PublishNoticeAsync(AgentNotice notice, CancellationToken cancellationToken);

    /// <summary>True when a notice with this delivery key is already stored for the household.</summary>
    Task<bool> HasNoticeAsync(Guid householdId, string deliveryKey, CancellationToken cancellationToken);
}
