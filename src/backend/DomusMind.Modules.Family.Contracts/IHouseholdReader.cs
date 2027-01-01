namespace DomusMind.Modules.Family.Contracts;

/// <summary>A household member as other modules see it: identity, names, sign-in link, role and manager flag.</summary>
/// <param name="Id">The member identifier.</param>
/// <param name="Name">The member's legal name.</param>
/// <param name="DisplayName">The preferred name when set, otherwise <paramref name="Name"/>.</param>
/// <param name="AuthUserId">The account linked to the member, when one exists (ADR-0002).</param>
/// <param name="Role">The role value: <c>Adult</c>, <c>Child</c> or <c>Pet</c>.</param>
/// <param name="IsManager">True when the member manages the household.</param>
public sealed record HouseholdMember(Guid Id, string Name, string DisplayName, Guid? AuthUserId, string Role, bool IsManager)
{
    public bool CanRemove(Guid? creatorId) => Role == "Adult" || Role == "Child" && Id == creatorId;
}

/// <summary>The household settings other modules read: time zone, first day of the week, language and date format.</summary>
public sealed record HouseholdSettings(string? TimeZoneId, string? FirstDayOfWeek, string? PrimaryLanguageCode,
    string? DateFormatPreference)
{
    public QuietHours QuietHours { get; init; } = QuietHours.Default;
}

/// <summary>When the household does not want to be disturbed, in its time zone. The start is inside and the end is outside.</summary>
public sealed record QuietHours(TimeOnly Start, TimeOnly End)
{
    public static QuietHours Default { get; } = new(new(22, 0), new(8, 0));

    public bool Contains(TimeOnly time) => Start < End ? time >= Start && time < End : time >= Start || time < End;
}

/// <summary>Reads household facts owned by the Family module, without tracking. Implemented by the Family module.</summary>
public interface IHouseholdReader
{
    /// <summary>The members of the household, or null when the household does not exist.</summary>
    Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken);

    Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken);

    /// <summary>The member with this identifier in any household, or null.</summary>
    Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken cancellationToken);

    /// <summary>The member of the household whose linked account is <paramref name="userId"/>, or null.</summary>
    Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken cancellationToken);

    /// <summary>The member linked to <paramref name="userId"/> in any household, or null.</summary>
    Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken cancellationToken);

    Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken);

    /// <summary>The settings of the household, or null when the household does not exist.</summary>
    Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken cancellationToken);
}
