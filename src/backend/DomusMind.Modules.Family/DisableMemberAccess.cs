using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Auth;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Family.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

internal static class DisableMemberAccess
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/families/{familyId:guid}/members/{memberId:guid}/disable-access", async (Guid familyId, Guid memberId, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(new DisableMemberAccessCommand(familyId, memberId, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record DisableMemberAccessCommand(
        Guid FamilyId,
        Guid MemberId,
        Guid RequestedByUserId) : ICommand<DisableMemberAccessResponse>;

    /// <summary>
    /// Admin-only: disables a member's auth account so they can no longer log in.
    /// All existing refresh tokens for that user are revoked immediately.
    /// </summary>
    internal sealed class DisableMemberAccessCommandHandler
        : ICommandHandler<DisableMemberAccessCommand, DisableMemberAccessResponse>
    {
        private readonly FamilyDbContext _dbContext;
        private readonly IFamilyMutationLock _mutationLock;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IAuthUserRepository _authUserRepository;
        private readonly IRefreshTokenService _refreshTokens;

        public DisableMemberAccessCommandHandler(
            FamilyDbContext dbContext,
            IFamilyMutationLock mutationLock,
            IFamilyAuthorizationService authorizationService,
            IAuthUserRepository authUserRepository,
            IRefreshTokenService refreshTokens)
        {
            _dbContext = dbContext;
            _mutationLock = mutationLock;
            _authorizationService = authorizationService;
            _authUserRepository = authUserRepository;
            _refreshTokens = refreshTokens;
        }

        public async Task<DisableMemberAccessResponse> Handle(
            DisableMemberAccessCommand command,
            CancellationToken cancellationToken)
        {
            await using var mutation = await _mutationLock.BeginAsync(command.FamilyId, command.RequestedByUserId, cancellationToken);
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);

            if (!canAccess)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

            var family = await _dbContext.Set<FamilyAggregate>()
                .AsNoTracking()
                .Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == FamilyId.From(command.FamilyId), cancellationToken);

            if (family is null)
                throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family was not found.");

            var requestingMember = family.Members.FirstOrDefault(m => m.AuthUserId == command.RequestedByUserId);
            if (requestingMember is null || !requestingMember.IsManager)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Only household managers can disable member access.");

            var memberId = MemberId.From(command.MemberId);
            var targetMember = family.Members.FirstOrDefault(m => m.Id == memberId);
            if (targetMember is null)
                throw new FamilyException(FamilyErrorCode.MemberNotFound, "Member was not found.");

            if (targetMember.Id == requestingMember.Id)
                throw new FamilyException(FamilyErrorCode.InvalidInput, "A manager cannot disable their own access.");

            MemberAccess.RequireCanWithdraw(targetMember, command.RequestedByUserId);
            if (!targetMember.AuthUserId.HasValue)
                throw new FamilyException(FamilyErrorCode.InvalidInput, "This member does not have a linked account.");

            var linkedUserId = targetMember.AuthUserId.Value;

            await _authUserRepository.DisableUserAsync(linkedUserId, cancellationToken);

            // Revoke all sessions immediately so in-flight tokens stop working at next refresh
            await _refreshTokens.RevokeAllForUserAsync(linkedUserId, cancellationToken);

            await _authUserRepository.SaveChangesAsync(cancellationToken);

            await mutation.CommitAsync(cancellationToken);
            return new DisableMemberAccessResponse(command.MemberId);
        }
    }
}
