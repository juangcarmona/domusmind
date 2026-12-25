using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Auth;
using DomusMind.Contracts.Auth;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Application.Features.Auth.GetCurrentUser;

public sealed class GetCurrentUserQueryHandler : IQueryHandler<GetCurrentUserQuery, MeResponse>
{
    private readonly IAuthUserRepository _users;
    private readonly IHouseholdReader _household;

    public GetCurrentUserQueryHandler(IAuthUserRepository users, IHouseholdReader household)
    {
        _users = users;
        _household = household;
    }

    public async Task<MeResponse> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken)
    {
        var user = await _users.FindByIdAsync(query.UserId, cancellationToken);
        if (user is null)
            throw new AuthException(AuthErrorCode.UserNotFound, "Authenticated user not found.");

        string? memberName = null;
        Guid? memberId = null;
        bool isManager = false;

        // Resolve the linked member for name and role from the MemberId stored on the auth user; accounts created
        // before MemberId was introduced fall back to the member that links the account.
        var member = user.MemberId is { } linkedMemberId
            ? await _household.FindMemberAsync(linkedMemberId, cancellationToken)
            : await _household.FindMemberByAccountAsync(query.UserId, cancellationToken);
        if (member is not null)
        {
            memberName = member.Name;
            memberId = member.Id;
            isManager = member.IsManager;
        }

        return new MeResponse(
            user.UserId,
            user.Email,
            user.DisplayName,
            memberId,
            memberName,
            isManager,
            user.MustChangePassword);
    }
}

