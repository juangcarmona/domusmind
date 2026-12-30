namespace DomusMind.Modules.Platform.Contracts;

/// <summary>Whether a watched source could be read for a household. "Unavailable" and "not allowed" are never "nothing new" (BR-TRIGGER-IS-NOT-PUBLICATION).</summary>
public enum JobSourceStatus
{
    Available,
    Unavailable,
    NotAllowed,
}

/// <summary>What a source tells the core: its current version and the bounded content a job may summarise. Content is household data and is never logged.</summary>
public sealed record JobSourceReading(JobSourceStatus Status, string? Version = null, string? Content = null)
{
    public static JobSourceReading Unavailable { get; } = new(JobSourceStatus.Unavailable);

    public static JobSourceReading NotAllowed { get; } = new(JobSourceStatus.NotAllowed);
}

/// <summary>
/// A household source a work trigger can watch, implemented by the module or the core that owns the records. It decides
/// whether the household may read the record; the trigger's own source grant is checked before it is asked.
/// </summary>
public interface IJobSource
{
    /// <summary>The source module name a trigger stores, for example "agenda".</summary>
    string Module { get; }

    Task<JobSourceReading> ReadAsync(Guid householdId, string recordId, CancellationToken cancellationToken);
}

/// <summary>How one send ended. Uncertain means the sink cannot say whether the text arrived.</summary>
public enum DeliveryOutcome
{
    Delivered,
    Failed,
    Uncertain,
}

/// <summary>The outcome of a send with a short reason code for a failure or an uncertainty. The reason never holds household text.</summary>
public sealed record DeliveryReport(DeliveryOutcome Outcome, string? Cause = null);

/// <summary>What a later check found about a delivery with an uncertain outcome.</summary>
public enum DeliveryCheck
{
    Delivered,
    NotDelivered,
    Unknown,
}

public enum PublicationDestination
{
    Private,
    TelegramFamilyGroup,
}

/// <summary>The recipient and destination approved in the core. For an operator job the recipient is its creator.</summary>
public sealed record PublicationAudience(Guid RecipientUserId, string AgentName, PublicationDestination Destination = PublicationDestination.Private,
    string? ScopeVersion = null, DateOnly? AgendaDay = null);

/// <summary>
/// One place a published draft goes, such as the internal chat. A channel is idempotent on the delivery key, which is stable for
/// one occurrence, so a repeat send after a partial failure writes nothing twice. A channel that cannot reach the audience
/// reports a failure; it never sends elsewhere.
/// </summary>
public interface IPublicationChannel
{
    PublicationDestination Destination => PublicationDestination.Private;

    Task<DeliveryReport> SendAsync(Guid householdId, string deliveryKey, string text, PublicationAudience audience, CancellationToken cancellationToken);

    Task<DeliveryCheck> CheckAsync(Guid householdId, string deliveryKey, PublicationAudience audience, CancellationToken cancellationToken);
}

/// <summary>
/// Where a published draft goes: the channels that serve its approved destination. The delivery key is stable for one
/// occurrence, so a sink can recognise a repeat. With no channel registered nothing is sent and the occurrence says so.
/// </summary>
public interface IPublicationSink
{
    Task<DeliveryReport> SendAsync(Guid householdId, string deliveryKey, string text, PublicationAudience audience, CancellationToken cancellationToken);

    Task<DeliveryCheck> CheckAsync(Guid householdId, string deliveryKey, PublicationAudience audience, CancellationToken cancellationToken);
}
