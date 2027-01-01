using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Family;

/// <summary>Contracts port for the host's access-invitation endpoints; it runs the Family use case through the dispatcher.</summary>
internal sealed class MemberAccessInvitations(ICommandDispatcher commands) : IMemberAccessInvitations
{
    public async Task<MemberAccessInvitation> InviteAsync(Guid familyId, Guid memberId, Guid requestedByUserId, string? email,
        CancellationToken cancellationToken)
    {
        var invitation = await commands.Dispatch(new ManageAccessInvitation.ManageAccessInvitationCommand(
            familyId, memberId, requestedByUserId, email), cancellationToken);
        return new MemberAccessInvitation(invitation!.Email, invitation.Token, invitation.ExpiresAtUtc);
    }

    public async Task<MemberAccessInvitation> RecoverAsync(Guid familyId, Guid memberId, Guid userId, bool operatorRecovery,
        string email, CancellationToken cancellationToken)
    {
        var invitation = await commands.Dispatch(new ManageAccessInvitation.ManageAccessInvitationCommand(
            familyId, memberId, userId, email, Recovery: true, OperatorRecovery: operatorRecovery), cancellationToken);
        return new MemberAccessInvitation(invitation!.Email, invitation.Token, invitation.ExpiresAtUtc);
    }

    public async Task RevokeAsync(Guid familyId, Guid memberId, Guid requestedByUserId, CancellationToken cancellationToken)
        => await commands.Dispatch(new ManageAccessInvitation.ManageAccessInvitationCommand(
            familyId, memberId, requestedByUserId, null, true), cancellationToken);
}
