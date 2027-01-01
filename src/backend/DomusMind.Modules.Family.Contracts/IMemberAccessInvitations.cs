namespace DomusMind.Modules.Family.Contracts;

/// <summary>An access invitation for a household member: the invited email, the one-time token and its expiry.</summary>
public sealed record MemberAccessInvitation(string Email, string Token, DateTime ExpiresAtUtc);

/// <summary>Invites a household member to sign in through the external identity provider, or revokes the invitation.</summary>
public interface IMemberAccessInvitations
{
    /// <summary>Invites the member; throws <see cref="FamilyException"/> when the caller is not a household manager.</summary>
    Task<MemberAccessInvitation> InviteAsync(Guid familyId, Guid memberId, Guid requestedByUserId, string? email,
        CancellationToken cancellationToken);

    Task<MemberAccessInvitation> RecoverAsync(Guid familyId, Guid memberId, Guid userId, bool operatorRecovery,
        string email, CancellationToken cancellationToken);

    Task RevokeAsync(Guid familyId, Guid memberId, Guid requestedByUserId, CancellationToken cancellationToken);
}
