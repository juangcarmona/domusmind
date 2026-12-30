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
public sealed record HomeReadQuestion(string? Room, string? Kind, string? Home = null, string? EntityId = null, Guid? ConnectionId = null);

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

/// <summary>Opaque authority for a disclosed reading or choice, independently checked before deferred delivery.</summary>
public sealed record HomeReadRevision(Guid ConnectionId, long Revision);

public sealed record HomeReadAnswer(HomeReadOutcome Outcome, HomeReading? Reading = null, HomeUnavailableReason? Reason = null,
    IReadOnlyList<string>? Homes = null, IReadOnlyList<HomeReadRevision>? Disclosure = null);

public sealed record HomeCatalogueQuery(string? Home, string? Room, string? Kind, int Offset);
public sealed record HomeCatalogueItem(string Home, string Room, string Kind, string EntityId);
public sealed record HomeCatalogueAnswer(IReadOnlyList<string> Homes, IReadOnlyList<HomeCatalogueItem> Entities,
    int? NextOffset, IReadOnlyList<HomeReadRevision> Disclosure);

/// <summary>
/// The only way conversations read homes (ADR-0023, ADR-0026): Telegram and the Chats agent tool call it and never read
/// Operation tables. Every call checks the member, the household, the home and the entity again.
/// </summary>
public interface IHomeConversations
{
    Task<HomeReadAnswer> ReadAsync(HomeAsker asker, HomeReadQuestion question, CancellationToken cancellationToken);

    Task<HomeCatalogueAnswer> ListAsync(HomeAsker asker, HomeCatalogueQuery query, CancellationToken ct) =>
        Task.FromResult(new HomeCatalogueAnswer([], [], null, []));

    /// <summary>Rechecks captured authority without reading a device or returning household data.</summary>
    Task<bool> IsDisclosureCurrentAsync(HomeAsker asker, IReadOnlyList<HomeReadRevision> disclosure, CancellationToken cancellationToken);
}
