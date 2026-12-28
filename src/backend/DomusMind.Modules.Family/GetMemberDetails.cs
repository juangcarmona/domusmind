using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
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

internal static class GetMemberDetails
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/families/{familyId:guid}/members/{memberId:guid}", async (Guid familyId, Guid memberId, ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await queries.Dispatch(new GetMemberDetailsQuery(familyId, memberId, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record GetMemberDetailsQuery(Guid FamilyId, Guid MemberId, Guid RequestedByUserId)
        : IQuery<MemberDetailResponse>;

    internal sealed class GetMemberDetailsQueryHandler : IQueryHandler<GetMemberDetailsQuery, MemberDetailResponse>
    {
        private readonly FamilyDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IAuthUserRepository _authUserRepository;

        public GetMemberDetailsQueryHandler(
            FamilyDbContext dbContext,
            IFamilyAuthorizationService authorizationService,
            IAuthUserRepository authUserRepository)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
            _authUserRepository = authUserRepository;
        }

        public async Task<MemberDetailResponse> Handle(GetMemberDetailsQuery query, CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, query.FamilyId, cancellationToken);

            if (!canAccess)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

            var family = await _dbContext.Set<FamilyAggregate>()
                .AsNoTracking()
                .Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == FamilyId.From(query.FamilyId), cancellationToken);

            if (family is null)
                throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family was not found.");

            var requestingMember = family.Members.FirstOrDefault(m => m.AuthUserId == query.RequestedByUserId);
            var isRequestingManager = requestingMember?.IsManager ?? false;

            var targetMember = family.Members.FirstOrDefault(m => m.Id == MemberId.From(query.MemberId));
            if (targetMember is null)
                throw new FamilyException(FamilyErrorCode.MemberNotFound, "Member was not found.");

            IReadOnlyDictionary<Guid, AuthUserStatusProjection> authStatus =
                new Dictionary<Guid, AuthUserStatusProjection>();

            if (targetMember.AuthUserId.HasValue)
                authStatus = await _authUserRepository.GetStatusByIdsAsync([targetMember.AuthUserId.Value], cancellationToken);

            var item = GetFamilyMembers.GetFamilyMembersQueryHandler.BuildDirectoryItem(
                targetMember, family.Id.Value, query.RequestedByUserId, isRequestingManager, authStatus);

            var lastLoginAtUtc = targetMember.AuthUserId.HasValue && authStatus.TryGetValue(targetMember.AuthUserId.Value, out var ap)
                ? ap.LastLoginAtUtc
                : null;

            return new MemberDetailResponse(
                item.MemberId,
                item.FamilyId,
                item.Name,
                item.PreferredName,
                item.Role,
                item.IsManager,
                item.BirthDate,
                item.JoinedAtUtc,
                item.AuthUserId,
                item.AccessStatus,
                item.LinkedEmail,
                lastLoginAtUtc,
                item.IsCurrentUser,
                item.HasAccount,
                item.CanGrantAccess,
                item.CanEdit,
                item.AvatarInitial,
                item.AvatarIconId,
                item.AvatarColorId,
                targetMember.PrimaryPhone,
                targetMember.PrimaryEmail,
                targetMember.HouseholdNote);
        }
    }
}
