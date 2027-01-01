namespace DomusMind.Infrastructure.Auth;

public sealed class ExternalAccessInvitation
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = "";
    public string TokenHash { get; set; } = "";
    public DateTime ExpiresAtUtc { get; set; }
    public Guid? RecoveryFamilyId { get; set; }
    public bool OperatorRecovery { get; set; }
    public bool Bootstrap { get; set; }
}
