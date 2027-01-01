using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Family;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Family;

/// <summary>The access of a person to DomusMind (LC-MEMBER-ACCESS), read from their account.</summary>
internal static class MemberAccess
{
    internal static void RequireCanWithdraw(FamilyMember member, Guid requester)
    {
        if (member.IsManager && member.AuthUserId != requester)
            throw new FamilyException(FamilyErrorCode.InvalidInput, "A manager cannot withdraw another manager's access.");
    }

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
