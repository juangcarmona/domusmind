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

internal static class AddMember
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/families/{familyId:guid}/members", async (Guid familyId, AddMemberRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(new AddMemberCommand(familyId, request.Name, request.Role, request.BirthDate, request.IsManager, currentUser.UserId.Value), ct);
                return Results.Created($"/api/families/{familyId}/members/{response.MemberId}", response);
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record AddMemberCommand(
        Guid FamilyId,
        string Name,
        string Role,
        DateOnly? BirthDate,
        bool IsManager,
        Guid RequestedByUserId)
        : ICommand<AddMemberResponse>;

    internal sealed class AddMemberCommandHandler : ICommandHandler<AddMemberCommand, AddMemberResponse>
    {
        private readonly FamilyDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;

        public AddMemberCommandHandler(
            FamilyDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
        }

        public async Task<AddMemberResponse> Handle(
            AddMemberCommand command,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.Name))
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Member name is required.");

            if (string.IsNullOrWhiteSpace(command.Role))
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Member role is required.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);

            if (!canAccess)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

            var family = await _dbContext.Set<FamilyAggregate>()
                .Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == FamilyId.From(command.FamilyId), cancellationToken);

            if (family is null)
                throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family was not found.");

            var memberId = MemberId.New();
            var name = MemberName.Create(command.Name);
            var role = MemberRole.Create(command.Role);
            var now = DateTime.UtcNow;

            try
            {
                family.AddMember(memberId, name, role, command.IsManager, command.BirthDate, now);
            }
            catch (InvalidOperationException ex)
            {
                throw new FamilyException(FamilyErrorCode.MemberAlreadyExists, ex.Message);
            }

            await _eventLogWriter.WriteAsync([family], cancellationToken);
            family.ClearDomainEvents();

            return new AddMemberResponse(memberId.Value, family.Id.Value, name.Value, role.Value, now);
        }
    }
}
