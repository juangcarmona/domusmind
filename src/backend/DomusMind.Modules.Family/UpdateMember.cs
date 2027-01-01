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
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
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
        private readonly IAuthUserRepository _accounts;
        private readonly ITaskReader _tasks;
        private readonly IResponsibilityAreaReader _areas;

        public UpdateMemberCommandHandler(
            FamilyDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IAuthUserRepository accounts, ITaskReader tasks, IResponsibilityAreaReader areas)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _accounts = accounts;
            _tasks = tasks;
            _areas = areas;
        }

        public async Task<UpdateMemberResponse> Handle(UpdateMemberCommand command, CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);

            if (!canAccess)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

            var (name, role) = PersonDetails.Create(command.Name, command.Role, command.IsManager, command.BirthDate);

            var family = await _dbContext.Set<FamilyAggregate>()
                .Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == FamilyId.From(command.FamilyId), cancellationToken);

            if (family is null)
                throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family was not found.");

            // A manager changes anyone. Anybody else changes only their own name and birth date.
            var requestingMember = family.Members.FirstOrDefault(m => m.AuthUserId == command.RequestedByUserId);
            var ownDetails = requestingMember is not null && requestingMember.Id.Value == command.MemberId
                && requestingMember.Role.Equals(role) && requestingMember.IsManager == command.IsManager;
            if (requestingMember is not { IsManager: true } && !ownDetails)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Only household managers can edit the role of a person or the details of others.");

            // Whoever changes somebody else stays a manager, so only a manager who gives up the role can leave the household without one.
            if (requestingMember is { IsManager: true } && !command.IsManager && requestingMember.Id.Value == command.MemberId
                && !await AnotherManagerHasAccessAsync(family, requestingMember, cancellationToken))
                throw new FamilyException(FamilyErrorCode.InvalidInput, "A household needs a manager. Make somebody else a manager with access first.");

            // BR-FAMILY-PET-RESTRICTIONS: reject before changing any member details.
            var target = family.Members.FirstOrDefault(m => m.Id.Value == command.MemberId);
            if (role.Equals(MemberRole.Pet) && target is not null
                && (target.AuthUserId.HasValue
                    || (await _tasks.ListAsync(command.FamilyId, new TaskListFilter(AssigneeId: command.MemberId, Limit: 1), cancellationToken)).Count > 0
                    || (await _areas.GetAssignmentsAsync(command.FamilyId, command.MemberId, cancellationToken)).Count > 0))
                throw new FamilyException(FamilyErrorCode.PetConversionRestricted,
                    "This person cannot become a pet while they have access, assigned tasks or areas. Remove these first.");

            var memberId = MemberId.From(command.MemberId);
            var now = DateTime.UtcNow;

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

        private async Task<bool> AnotherManagerHasAccessAsync(FamilyAggregate family, FamilyMember manager, CancellationToken cancellationToken)
        {
            var others = family.Members.Where(m => m.IsManager && m.Id != manager.Id && m.AuthUserId.HasValue).Select(m => m.AuthUserId!.Value).ToList();
            var accounts = await _accounts.GetStatusByIdsAsync(others, cancellationToken);
            return accounts.Values.Any(account => MemberAccess.StatusOf(account) == MemberAccessStatus.Active);
        }
    }
}
