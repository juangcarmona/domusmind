namespace DomusMind.Modules.Operation.Contracts;

/// <summary>Where a household member is asking. Security devices may be used from <see cref="WebChats"/> only (BR-HOME-ACCESS).</summary>
public enum HomeChannel
{
    WebChats,
    Telegram,
}

/// <summary>
/// Who asks and from where. The caller names a signed-in or bound account and the household; the module resolves the
/// member, role and manager status itself through <see cref="IHomeMembers"/>, so a caller can never claim to be an adult.
/// <paramref name="ConversationId"/> identifies the Telegram conversation, so a confirmation is only valid where it was offered.
/// </summary>
public sealed record HomeAsker(Guid FamilyId, Guid UserId, HomeChannel Channel, Guid? ConversationId = null);

/// <summary>A question about one room and one kind of reading, such as the temperature of the kitchen. <paramref name="Home"/> narrows it to a home by name.</summary>
public sealed record HomeReadQuestion(string Room, string Kind, string? Home = null);

public enum HomeReadOutcome
{
    Available,
    Ambiguous,
    Unavailable,
}

public enum HomeUnavailableReason
{
    /// <summary>No readable match: unknown, unclassified, restricted or in a home that is not open to this household. The answer does not say which.</summary>
    NotAvailable,

    /// <summary>The home did not answer. The answer is unknown, never a guess (UC-ASK-ABOUT-THE-HOME).</summary>
    Unreachable,
}

/// <summary>A reading with its exact source and the age it had when it was read. No age makes it stale (FR-HOME-READINGS).</summary>
public sealed record HomeReading(string Home, string Room, string Kind, string Value, string? Unit, string Source, DateTimeOffset ObservedAt, TimeSpan Age);

public sealed record HomeReadAnswer(HomeReadOutcome Outcome, HomeReading? Reading = null, HomeUnavailableReason? Reason = null, IReadOnlyList<string>? Homes = null);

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

public sealed record HomeActionRequest(string Room, string Kind, HomeActionVerb Verb, string? Home = null);

public enum HomeOfferStatus
{
    /// <summary>Shown to the member, who must confirm once.</summary>
    Offered,
    Ambiguous,
    NotAvailable,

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

    Cancelled,
}

/// <summary>What the device reports after the action. <see cref="Value"/> is the reported state, not the requested one.</summary>
public sealed record HomeReportedState(string Value, DateTimeOffset ObservedAt);

public sealed record HomeConfirmAnswer(HomeConfirmStatus Status, string? Description = null, HomeReportedState? Reported = null);

/// <summary>
/// The only way conversations reach homes (ADR-0023, ADR-0026): Telegram and the Chats agent tools call it and never read
/// Operation tables. Every call checks the member, the household, the home and the entity again.
/// </summary>
public interface IHomeConversations
{
    Task<HomeReadAnswer> ReadAsync(HomeAsker asker, HomeReadQuestion question, CancellationToken cancellationToken);

    Task<HomeOfferAnswer> OfferActionAsync(HomeAsker asker, HomeActionRequest request, CancellationToken cancellationToken);

    Task<HomeConfirmAnswer> ConfirmActionAsync(HomeAsker asker, string code, CancellationToken cancellationToken);

    Task<HomeConfirmAnswer> CancelActionAsync(HomeAsker asker, string code, CancellationToken cancellationToken);
}
