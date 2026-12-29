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

internal static class CompleteOnboarding
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/families/{familyId:guid}/onboarding", async (Guid familyId, CompleteOnboardingRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(new CompleteOnboardingCommand(familyId, currentUser.UserId.Value, request.SelfName, request.SelfBirthDate,
                    request.AdditionalMembers?.Select(m => new AdditionalMemberInput(m.Name, m.BirthDate, m.Type, m.Manager)).ToList() ?? []), ct);
                return Results.Ok(response);
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record AdditionalMemberInput(
        string Name,
        DateOnly? BirthDate,
        string? Type,
        bool Manager);

    internal sealed record CompleteOnboardingCommand(
        Guid FamilyId,
        Guid RequestedByUserId,
        string SelfName,
        DateOnly? SelfBirthDate,
        IReadOnlyCollection<AdditionalMemberInput> AdditionalMembers)
        : ICommand<CompleteOnboardingResponse>;

    internal sealed class CompleteOnboardingCommandHandler
        : ICommandHandler<CompleteOnboardingCommand, CompleteOnboardingResponse>
    {
        private readonly FamilyDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;

        public CompleteOnboardingCommandHandler(
            FamilyDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
        }

        public async Task<CompleteOnboardingResponse> Handle(
            CompleteOnboardingCommand command,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.SelfName))
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Your name is required.");

            foreach (var additional in command.AdditionalMembers)
            {
                if (string.IsNullOrWhiteSpace(additional.Name))
                    throw new FamilyException(FamilyErrorCode.InvalidInput, "Each member must have a name.");

                var mappedRole = MapType(additional.Type);
                if (additional.Manager && mappedRole != "Adult")
                    throw new FamilyException(
                        FamilyErrorCode.InvalidInput,
                        $"Manager role can only be assigned to adult members, but '{additional.Name}' has type '{additional.Type}'.");
            }

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);

            if (!canAccess)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

            var family = await _dbContext.Set<FamilyAggregate>()
                .Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == FamilyId.From(command.FamilyId), cancellationToken);

            if (family is null)
                throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family was not found.");

            // Setup happens once. Repeating it would make its caller a manager.
            if (family.Members.Count > 0)
                throw new FamilyException(FamilyErrorCode.FamilyAlreadyExists, "This household is already set up.");

            var now = DateTime.UtcNow;
            var self = PersonDetails.Create(command.SelfName, MemberRole.Adult.Value, true, command.SelfBirthDate);
            var addedMembers = new List<FamilyMember>();

            try
            {
                var creatorId = MemberId.New();
                var creator = family.AddMember(
                    creatorId,
                    self.Name,
                    self.Role,
                    true,
                    command.SelfBirthDate,
                    now,
                    command.RequestedByUserId);
                addedMembers.Add(creator);

                foreach (var additional in command.AdditionalMembers)
                {
                    var memberId = MemberId.New();
                    var (name, role) = PersonDetails.Create(additional.Name, MapType(additional.Type), additional.Manager, additional.BirthDate);
                    var member = family.AddMember(
                        memberId,
                        name,
                        role,
                        additional.Manager,
                        additional.BirthDate,
                        now);
                    addedMembers.Add(member);
                }
            }
            catch (InvalidOperationException ex)
            {
                throw new FamilyException(FamilyErrorCode.InvalidInput, ex.Message);
            }

            await _eventLogWriter.WriteAsync([family], cancellationToken);
            family.ClearDomainEvents();

            return new CompleteOnboardingResponse(
                family.Id.Value,
                family.Name.Value,
                addedMembers
                    .Select(m => new OnboardingMemberItem(
                        m.Id.Value,
                        m.Name.Value,
                        m.Role.Value,
                        m.IsManager,
                        m.BirthDate,
                        m.JoinedAtUtc))
                    .ToList()
                    .AsReadOnly());
        }

        private static string MapType(string? type) => (type?.ToLowerInvariant()) switch
        {
            "child" => "Child",
            "pet" => "Pet",
            _ => "Adult",
        };
    }
}
