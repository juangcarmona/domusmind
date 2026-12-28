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

internal static class UpdateMember
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPut("/api/families/{familyId:guid}/members/{memberId:guid}", async (Guid familyId, Guid memberId, UpdateMemberRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(new UpdateMemberCommand(familyId, memberId, request.Name, request.Role, request.BirthDate, request.IsManager, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record UpdateMemberCommand(
        Guid FamilyId,
        Guid MemberId,
        string Name,
        string Role,
        DateOnly? BirthDate,
        bool IsManager,
        Guid RequestedByUserId) : ICommand<UpdateMemberResponse>;

    internal sealed class UpdateMemberCommandHandler : ICommandHandler<UpdateMemberCommand, UpdateMemberResponse>
    {
        private readonly FamilyDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;

        public UpdateMemberCommandHandler(
            FamilyDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
        }

        public async Task<UpdateMemberResponse> Handle(UpdateMemberCommand command, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.Name))
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Member name is required.");

            if (string.IsNullOrWhiteSpace(command.Role))
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Member role is required.");

            if (command.BirthDate.HasValue && command.BirthDate.Value >= DateOnly.FromDateTime(DateTime.UtcNow))
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Birth date must be in the past.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);

            if (!canAccess)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

            var family = await _dbContext.Set<FamilyAggregate>()
                .Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == FamilyId.From(command.FamilyId), cancellationToken);

            if (family is null)
                throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family was not found.");

            // Ensure the requesting user is a manager
            var requestingMember = family.Members.FirstOrDefault(m => m.AuthUserId == command.RequestedByUserId);
            if (requestingMember is null || !requestingMember.IsManager)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Only household managers can edit member details.");

            var name = MemberName.Create(command.Name);
            var role = MemberRole.Create(command.Role);
            var memberId = MemberId.From(command.MemberId);
            var now = DateTime.UtcNow;

            if (command.IsManager && role.Value != "Adult")
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Manager role can only be assigned to adult members.");

            FamilyMember updatedMember;
            try
            {
                updatedMember = family.UpdateMember(memberId, name, role, command.IsManager, command.BirthDate, now);
            }
            catch (InvalidOperationException ex)
            {
                throw new FamilyException(FamilyErrorCode.MemberNotFound, ex.Message);
            }

            await _eventLogWriter.WriteAsync([family], cancellationToken);
            family.ClearDomainEvents();

            return new UpdateMemberResponse(
                updatedMember.Id.Value,
                family.Id.Value,
                updatedMember.Name.Value,
                updatedMember.Role.Value,
                updatedMember.IsManager,
                updatedMember.BirthDate,
                updatedMember.JoinedAtUtc);
        }
    }
}
