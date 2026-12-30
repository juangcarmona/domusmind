using System.Text.Json;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Used when a host has not configured a transport. Reports an unreachable home and sends no actions.
/// </summary>
internal sealed class UnreachableHomeAssistant : IHomeReadingAdapter, IHomeActionAdapter
{
    public HomeActionOperation? OperationFor(string entityId, HomeActionVerb verb) => null;
    public bool IsConfigured(Guid connectionId) => false;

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

internal sealed record HomeActionOperation(string Key, string? Definition = null);

/// <summary>
/// Sends one reviewed action to one entity of one connection. It must not retry: a failure that leaves the outcome open
/// (timeout, lost reply) is reported by throwing, and the caller treats it as unknown (FR-HOME-ACTIONS).
/// </summary>
internal sealed record HomePreparedAction(string EntityId, string Operation, Dictionary<string, JsonElement> Arguments,
    string Definition, string Label);

internal interface IHomeActionAdapter
{
    Task<IReadOnlyList<HomeDeviceAction>> DiscoverAsync(Guid connectionId, string entityId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<HomeDeviceAction>>([]);

    Task<HomeSendResult> SendDiscoveredAsync(Guid connectionId, HomePreparedAction action, CancellationToken ct) =>
        Task.FromResult(HomeSendResult.Rejected);

    Task<HomeReportedState?> ReadDiscoveredResultAsync(Guid connectionId, HomePreparedAction action, DateTimeOffset sentAt, CancellationToken ct) =>
        Task.FromResult<HomeReportedState?>(null);

    // Existing synthetic implementations model one generic reviewed operation. The HTTP transport overrides this per service.
    HomeActionOperation? OperationFor(string entityId, HomeActionVerb verb) => new("call-service");

    Task<HomeSendResult> SendAsync(Guid connectionId, string entityId, HomeActionVerb verb, CancellationToken cancellationToken);
}
