using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Family;

namespace DomusMind.Modules.Family;

/// <summary>The access of a person to DomusMind (LC-MEMBER-ACCESS), read from their account.</summary>
internal static class MemberAccess
{
    internal static MemberAccessStatus StatusOf(AuthUserStatusProjection? account) => account switch
    {
        null => MemberAccessStatus.NoAccess,
        { IsDisabled: true } => MemberAccessStatus.Disabled,
        { IsUninvited: true } => MemberAccessStatus.NoAccess,
        { MustChangePassword: true, LastLoginAtUtc: null } => MemberAccessStatus.InvitedOrProvisioned,
        { MustChangePassword: true } => MemberAccessStatus.PasswordResetRequired,
        _ => MemberAccessStatus.Active,
    };
}
