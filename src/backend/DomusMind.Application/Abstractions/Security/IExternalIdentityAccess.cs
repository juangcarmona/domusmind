namespace DomusMind.Application.Abstractions.Security;

public sealed record ExternalIdentity(string Issuer, string Subject, string? Email, bool EmailVerified);
public sealed record ExternalSession(Guid UserId, string Email, int Version);
public sealed record AccessInvitation(string Email, string Token, DateTime ExpiresAtUtc);

public sealed record RecoveryMessage(Guid Id, string Name, DateTime SentAtUtc, bool IsTarget);

/// <summary>Application access bindings; provider accounts alone grant no access.</summary>
public interface IExternalIdentityAccess
{
    Task<ExternalSession?> FindAsync(ExternalIdentity identity, CancellationToken cancellationToken);
    Task<bool> IsCurrentAsync(Guid userId, int version, CancellationToken cancellationToken);
    Task<AccessInvitation> InviteAsync(Guid userId, string email, CancellationToken cancellationToken);
    Task<AccessInvitation> RecoverAsync(Guid familyId, Guid memberId, Guid senderId, bool operatorRecovery,
        string email, CancellationToken cancellationToken);
    Task<IReadOnlyList<RecoveryMessage>> NoticesAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> DismissNoticeAsync(Guid userId, Guid noticeId, CancellationToken cancellationToken);
    Task RevokeAsync(Guid userId, CancellationToken cancellationToken);
    Task<ExternalSession?> AcceptAsync(ExternalIdentity identity, string token, CancellationToken cancellationToken);
    Task DesignateAdministratorAsync(string email, CancellationToken cancellationToken);
    Task<ExternalSession?> ClaimAdministratorAsync(ExternalIdentity identity, CancellationToken cancellationToken);
}
