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

internal static class UpdateMemberProfile
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPatch("/api/families/{familyId:guid}/members/{memberId:guid}/profile", async (Guid familyId, Guid memberId, UpdateMemberProfileRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(new UpdateMemberProfileCommand(familyId, memberId, currentUser.UserId.Value, request.PreferredName, request.PrimaryPhone,
                    request.PrimaryEmail, request.HouseholdNote, request.AvatarIconId, request.AvatarColorId), ct);
                return Results.Ok(response);
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record UpdateMemberProfileCommand(
        Guid FamilyId,
        Guid MemberId,
        Guid RequestedByUserId,
        string? PreferredName,
        string? PrimaryPhone,
        string? PrimaryEmail,
        string? HouseholdNote,
        int? AvatarIconId,
        int? AvatarColorId) : ICommand<UpdateMemberProfileResponse>;

    internal sealed class UpdateMemberProfileCommandHandler : ICommandHandler<UpdateMemberProfileCommand, UpdateMemberProfileResponse>
    {
        private readonly FamilyDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;

        public UpdateMemberProfileCommandHandler(
            FamilyDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
        }

        public async Task<UpdateMemberProfileResponse> Handle(UpdateMemberProfileCommand command, CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);

            if (!canAccess)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

            var family = await _dbContext.Set<FamilyAggregate>()
                .Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == FamilyId.From(command.FamilyId), cancellationToken);

            if (family is null)
                throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family was not found.");

            // Only the member themselves or a manager may update profile fields
            var requestingMember = family.Members.FirstOrDefault(m => m.AuthUserId == command.RequestedByUserId);
            var isManager = requestingMember?.IsManager ?? false;
            var isSelf = requestingMember?.Id.Value == command.MemberId;

            if (!isManager && !isSelf)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Only household managers or the member themselves can update profile details.");

            var memberId = MemberId.From(command.MemberId);
            FamilyMember updatedMember;
            try
            {
                updatedMember = family.UpdateMemberProfile(
                    memberId,
                    command.PreferredName,
                    command.PrimaryPhone,
                    command.PrimaryEmail,
                    command.HouseholdNote,
                    command.AvatarIconId,
                    command.AvatarColorId,
                    DateTime.UtcNow);
            }
            catch (InvalidOperationException ex)
            {
                throw new FamilyException(FamilyErrorCode.MemberNotFound, ex.Message);
            }

            await _eventLogWriter.WriteAsync([family], cancellationToken);
            family.ClearDomainEvents();

            return new UpdateMemberProfileResponse(
                updatedMember.Id.Value,
                family.Id.Value,
                updatedMember.PreferredName,
                updatedMember.PrimaryPhone,
                updatedMember.PrimaryEmail,
                updatedMember.HouseholdNote,
                updatedMember.AvatarIconId,
                updatedMember.AvatarColorId);
        }
    }
}
