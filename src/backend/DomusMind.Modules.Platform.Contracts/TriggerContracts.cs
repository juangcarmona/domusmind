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

/// <summary>
/// Where a published draft goes. The documents define no channel for work triggers, so the default sink reports that none
/// is configured. The delivery key is stable for one occurrence, so a sink can recognise a repeat.
/// </summary>
public interface IPublicationSink
{
    Task<DeliveryReport> SendAsync(Guid householdId, string deliveryKey, string text, CancellationToken cancellationToken);

    Task<DeliveryCheck> CheckAsync(Guid householdId, string deliveryKey, CancellationToken cancellationToken);
}
