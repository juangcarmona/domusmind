using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Family;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Family.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

internal static class GetFamilyMembers
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/families/{familyId:guid}/members", async (Guid familyId, ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await queries.Dispatch(new GetFamilyMembersQuery(familyId, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record GetFamilyMembersQuery(Guid FamilyId, Guid RequestedByUserId)
        : IQuery<IReadOnlyCollection<MemberDirectoryItemResponse>>;

    internal sealed class GetFamilyMembersQueryHandler
        : IQueryHandler<GetFamilyMembersQuery, IReadOnlyCollection<MemberDirectoryItemResponse>>
    {
        private readonly FamilyDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IAuthUserRepository _authUserRepository;

        public GetFamilyMembersQueryHandler(
            FamilyDbContext dbContext,
            IFamilyAuthorizationService authorizationService,
            IAuthUserRepository authUserRepository)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
            _authUserRepository = authUserRepository;
        }

        public async Task<IReadOnlyCollection<MemberDirectoryItemResponse>> Handle(
            GetFamilyMembersQuery query,
            CancellationToken cancellationToken)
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

            var linkedUserIds = family.Members
                .Where(m => m.AuthUserId.HasValue)
                .Select(m => m.AuthUserId!.Value)
                .ToList();

            var authStatus = await _authUserRepository.GetStatusByIdsAsync(linkedUserIds, cancellationToken);

            return family.Members
                .OrderBy(m => m.Role.Value switch { "Adult" => 0, "Child" => 1, "Pet" => 2, _ => 3 })
                .ThenByDescending(m => m.IsManager)
                .ThenBy(m => AccessSortOrder(m, authStatus))
                .ThenBy(m => m.DisplayName, StringComparer.OrdinalIgnoreCase)
                .Select(m => BuildDirectoryItem(m, family.Id.Value, query.RequestedByUserId, isRequestingManager, authStatus))
                .ToList()
                .AsReadOnly();
        }

        // Active before inactive: managers first ensured above, then sort non-active last
        private static int AccessSortOrder(FamilyMember m, IReadOnlyDictionary<Guid, AuthUserStatusProjection> authStatus)
        {
            if (!m.AuthUserId.HasValue) return 2;
            if (!authStatus.TryGetValue(m.AuthUserId.Value, out var p)) return 2;
            if (p.IsDisabled) return 3;
            return 1; // has account and enabled
        }

        internal static MemberDirectoryItemResponse BuildDirectoryItem(
            FamilyMember m,
            Guid familyId,
            Guid requestedByUserId,
            bool isRequestingManager,
            IReadOnlyDictionary<Guid, AuthUserStatusProjection> authStatus)
        {
            MemberAccessStatus status;
            string? linkedEmail = null;

            if (!m.AuthUserId.HasValue)
            {
                status = MemberAccessStatus.NoAccess;
            }
            else if (authStatus.TryGetValue(m.AuthUserId.Value, out var projection))
            {
                linkedEmail = projection.Email;
                if (projection.IsDisabled)
                    status = MemberAccessStatus.Disabled;
                else if (projection.MustChangePassword && projection.LastLoginAtUtc is null)
                    status = MemberAccessStatus.InvitedOrProvisioned;
                else if (projection.MustChangePassword)
                    status = MemberAccessStatus.PasswordResetRequired;
                else
                    status = MemberAccessStatus.Active;
            }
            else
            {
                status = MemberAccessStatus.NoAccess;
            }

            var isCurrentUser = m.AuthUserId == requestedByUserId;
            var hasAccount = m.AuthUserId.HasValue;
            var isPet = m.Role.Value == "Pet";

            // Managers can grant access to non-pet members that don't already have an account
            var canGrantAccess = isRequestingManager && !hasAccount && !isPet;

            // Managers can edit anyone; members can edit themselves
            var canEdit = isRequestingManager || isCurrentUser;

            return new MemberDirectoryItemResponse(
                m.Id.Value,
                familyId,
                m.Name.Value,
                m.PreferredName,
                m.Role.Value,
                m.IsManager,
                m.BirthDate,
                m.JoinedAtUtc,
                m.AuthUserId,
                status,
                linkedEmail,
                isCurrentUser,
                hasAccount,
                canGrantAccess,
                canEdit,
                m.DisplayName.Length > 0 ? m.DisplayName[0].ToString().ToUpperInvariant() : "?",
                m.AvatarIconId,
                m.AvatarColorId,
                m.AuthUserId.HasValue && authStatus.TryGetValue(m.AuthUserId.Value, out var bound) && bound.ExternalIdentityBound);
        }
    }
}
