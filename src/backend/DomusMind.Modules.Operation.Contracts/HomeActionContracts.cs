using System.Text.Json;

namespace DomusMind.Modules.Operation.Contracts;

/// <summary>The closed set of things a member can ask a device to do. Nothing edits Home Assistant automations or configuration.</summary>
public enum HomeActionVerb
{
    TurnOn,
    TurnOff,
    Open,
    Close,
    Lock,
    Unlock,
}

public sealed record HomeActionRequest(string? Room, string? Kind, HomeActionVerb Verb, string? Home = null, string? EntityId = null);

public sealed record HomeDeviceActionRequest(string EntityId, string Operation, JsonElement Arguments, bool UseMaximumIfLower = false);

public sealed record HomeActionBatchRequest(string Home, IReadOnlyList<HomeDeviceActionRequest> Actions);

public sealed record HomeActionInput(string Type, decimal? Minimum = null, decimal? Maximum = null,
    IReadOnlyList<string>? Choices = null, bool Required = false);

public sealed record HomeDeviceAction(string Operation, IReadOnlyDictionary<string, HomeActionInput> Inputs, string? Unit = null);

public sealed record HomeActionDiscovery(HomeOfferStatus Status, IReadOnlyList<HomeDeviceAction> Actions);

public enum HomeOfferStatus
{
    /// <summary>Shown to the member, who must confirm once.</summary>
    Offered,
    Ambiguous,
    NotAvailable,
    ActionConsentRequired,

    /// <summary>A security device was asked for in Telegram: the product refuses and says where an adult can do it.</summary>
    SecurityOnlyInWebChats,

    /// <summary>A child asked for a security device in Chats.</summary>
    SecurityOnlyForAdults,
}

public sealed record HomeActionOffer(string Code, string Description, DateTimeOffset ExpiresAt);

public sealed record HomeOfferAnswer(HomeOfferStatus Status, HomeActionOffer? Offer = null);

public enum HomeConfirmStatus
{
    /// <summary>The action was sent once and the device reported the expected state.</summary>
    Done,

    /// <summary>The action was sent once and the device did not report the new state in time. It is never sent again.</summary>
    ResultUnknown,

    /// <summary>Nothing was sent: the home could not be reached, refused the action or authority changed.</summary>
    NotSent,

    /// <summary>No live offer of this member in this conversation: wrong member, other conversation, expired, cancelled or never offered.</summary>
    NoSuchOffer,

    /// <summary>The offer was already confirmed. Nothing was sent now.</summary>
    AlreadyUsed,

    OfferChanged,

    Cancelled,
}

/// <summary>What the device reports after the action. <see cref="Value"/> is the reported state, not the requested one.</summary>
public sealed record HomeReportedState(string Value, DateTimeOffset ObservedAt);

public sealed record HomeTargetOutcome(string Target, HomeConfirmStatus Status, HomeReportedState? Reported = null);

public sealed record HomeConfirmAnswer(HomeConfirmStatus Status, string? Description = null,
    HomeReportedState? Reported = null, IReadOnlyList<HomeTargetOutcome>? Targets = null);

/// <summary>
/// Acting on devices (BR-HOME-ACCESS, FR-HOME-ACTIONS). An offer is shown first and persisted; only the member who asked
/// confirms it, once, in the conversation where it was shown. Every call checks the member, the household, the home and the
/// entity again, and one confirmation sends at most one action.
/// </summary>
public interface IHomeActions
{
    Task<HomeOfferAnswer> OfferAsync(HomeAsker asker, HomeActionRequest request, CancellationToken cancellationToken);

    Task<HomeActionDiscovery> DiscoverAsync(HomeAsker asker, string home, string entityId, CancellationToken ct) =>
        Task.FromResult(new HomeActionDiscovery(HomeOfferStatus.NotAvailable, []));

    Task<HomeOfferAnswer> OfferBatchAsync(HomeAsker asker, HomeActionBatchRequest request, CancellationToken ct) =>
        Task.FromResult(new HomeOfferAnswer(HomeOfferStatus.NotAvailable));

    Task<HomeConfirmAnswer> ConfirmAsync(HomeAsker asker, string code, CancellationToken cancellationToken);

    Task<HomeConfirmAnswer> ConfirmWithAuthorityAsync(HomeAsker asker, string code, Func<CancellationToken, Task<bool>> current,
        CancellationToken ct) => ConfirmAsync(asker, code, ct);

    Task<HomeConfirmAnswer> CancelAsync(HomeAsker asker, string code, CancellationToken cancellationToken);

    /// <summary>The live offers of the asking member, so Chats can show them with Confirm and Cancel.</summary>
    Task<bool> IsDisclosureCurrentAsync(HomeAsker asker, string code, CancellationToken ct) => Task.FromResult(false);

    Task<IReadOnlyList<HomeActionOffer>> PendingAsync(HomeAsker asker, CancellationToken cancellationToken);
}
