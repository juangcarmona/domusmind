namespace DomusMind.Modules.Knowledge.Contracts;

/// <summary>Types of agent memory (BR-MEMORY-IS-NOT-AUTHORITY). Decisions and results start as proposals.</summary>
public static class MemoryTypes
{
    public const string PrivateNote = "private_note";
    public const string SessionContext = "session_context";
    public const string Handoff = "handoff";
    public const string Decision = "decision";
    public const string Result = "result";

    public static IReadOnlyList<string> All { get; } = [PrivateNote, SessionContext, Handoff, Decision, Result];

    /// <summary>True for the types that become usable only when a person with authority accepts an exact version.</summary>
    public static bool NeedsAcceptance(string type) => type is Decision or Result;
}

/// <summary>
/// Who acts on memory. A household member acts as <c>member:{id}</c>; an agent session acts as <c>session:{work item id}</c>.
/// The audience of an entry is one actor or <see cref="MemoryActors.Household"/>.
/// </summary>
public static class MemoryActors
{
    public const string Household = "household";

    public static string Member(Guid id) => $"member:{id:D}";

    public static string Session(Guid workItemId) => $"session:{workItemId:D}";

    public static bool IsActor(string? value) =>
        value is not null
        && (value.StartsWith("member:", StringComparison.Ordinal) || value.StartsWith("session:", StringComparison.Ordinal))
        && Guid.TryParse(value.AsSpan(value.IndexOf(':') + 1), out _);

    public static bool IsMember(string actor) => actor.StartsWith("member:", StringComparison.Ordinal);
}

/// <summary>The owning module, record and exact version a memory entry came from. Absent for entries that hold no household information.</summary>
public sealed record MemorySourceRef(string Module, string RecordId, string Version);

/// <summary>A memory entry as a reader sees it. <see cref="Body"/> is null while the entry is marked to be checked again: it is not usable.</summary>
public sealed record MemoryView(
    Guid Id, string Type, string Owner, string Audience, string State, int Version, MemorySourceRef? Source,
    DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, int? AcceptedVersion, string? AcceptedBy, string? Body);

public sealed record RecordMemoryRequest(string Type, string Audience, string Body, DateTimeOffset ExpiresAt, MemorySourceRef? Source);

public sealed record EditMemoryRequest(string Body);

/// <summary>Accepts exactly this version of a decision or result.</summary>
public sealed record AcceptMemoryRequest(int Version);

public sealed record SealHandoffRequest(string Recipient, string Objective, IReadOnlyList<Guid> EntryIds);

public sealed record CorrectHandoffRequest(string Objective, IReadOnlyList<Guid> EntryIds);

public sealed record HandoffSealed(Guid Id, int Version);

/// <summary>Acknowledges exactly this version of a handoff. It records receipt only.</summary>
public sealed record AcknowledgeHandoffRequest(int Version);

/// <summary>
/// What a recipient gets when it opens a handoff. A complete handoff holds every listed entry. An incomplete one holds none of them
/// and names the identifiers that could not be delivered (expired, withdrawn, to be checked again or not readable by the recipient).
/// </summary>
public sealed record HandoffOpening(
    Guid Id, int Version, string Sender, string Objective, bool Complete, bool Acknowledged,
    IReadOnlyList<MemoryView> Entries, IReadOnlyList<Guid> MissingEntryIds);

/// <summary>
/// Implemented by an owning module so Knowledge can compare the version a memory entry came from with the current one.
/// A null answer means the record was removed.
/// </summary>
public interface ISourceVersions
{
    string OwningModule { get; }

    Task<string?> CurrentVersionAsync(string recordId, CancellationToken cancellationToken);
}

/// <summary>Decides which members may accept a proposal. The product model does not yet say who holds that authority (recorded gap).</summary>
public interface IMemoryAcceptanceAuthority
{
    Task<bool> MayAcceptAsync(Guid memberId, CancellationToken cancellationToken);
}
