using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Used until a real Home Assistant transport exists: it never answers, so every read is unknown and nothing is ever sent.
/// The REST adapter, credential custody and address handling are separate work (evidence.md, "Gaps").
/// </summary>
internal sealed class UnreachableHomeAssistant : IHomeReadingAdapter, IHomeActionAdapter
{
    public Task<HomeSendResult> SendAsync(Guid connectionId, string entityId, HomeActionVerb verb, CancellationToken cancellationToken) =>
        throw new HttpRequestException("No Home Assistant transport is configured.");

    public Task<HomeObservation?> ReadAsync(Guid connectionId, string entityId, CancellationToken cancellationToken) =>
        throw new HttpRequestException("No Home Assistant transport is configured.");
}

internal enum HomeSendResult
{
    /// <summary>The home accepted the action. Whether the device changed is read afterwards.</summary>
    Accepted,

    /// <summary>The home answered that it will not do it. Nothing changed.</summary>
    Rejected,
}

/// <summary>
/// Sends one reviewed action to one entity of one connection. It must not retry: a failure that leaves the outcome open
/// (timeout, lost reply) is reported by throwing, and the caller treats it as unknown (FR-HOME-ACTIONS).
/// </summary>
internal interface IHomeActionAdapter
{
    Task<HomeSendResult> SendAsync(Guid connectionId, string entityId, HomeActionVerb verb, CancellationToken cancellationToken);
}
