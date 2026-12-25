namespace DomusMind.Modules.Chats.Contracts;

/// <summary>A household member as Chats needs to see it: identity, sign-in link, display name and manager flag.</summary>
public sealed record ChatHouseholdMember(Guid Id, Guid? AuthUserId, string DisplayName, bool IsManager);

/// <summary>Reads household members owned by Family; implemented by the host.</summary>
public interface IChatHouseholdMembers
{
    /// <summary>Returns the members of the household, or null when the household does not exist.</summary>
    Task<IReadOnlyList<ChatHouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken);
}
