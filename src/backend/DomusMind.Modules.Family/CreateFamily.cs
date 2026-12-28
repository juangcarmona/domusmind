using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Family.Persistence;
using DomusMind.Modules.Languages.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

internal static class CreateFamily
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/families", async (CreateFamilyRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(new CreateFamilyCommand(request.Name, request.PrimaryLanguageCode, currentUser.UserId.Value), ct);
                return Results.Created($"/api/families/{response.FamilyId}", response);
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record CreateFamilyCommand(string Name, string? PrimaryLanguageCode, Guid RequestedByUserId)
        : ICommand<CreateFamilyResponse>;

    internal sealed class CreateFamilyCommandHandler : ICommandHandler<CreateFamilyCommand, CreateFamilyResponse>
    {
        private readonly FamilyDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAccessGranter _familyAccessGranter;
        private readonly ISupportedLanguageReader _languageReader;
        private readonly IUserFamilyAccessReader _familyAccessReader;

        public CreateFamilyCommandHandler(
            FamilyDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAccessGranter familyAccessGranter,
            ISupportedLanguageReader languageReader,
            IUserFamilyAccessReader familyAccessReader)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _familyAccessGranter = familyAccessGranter;
            _languageReader = languageReader;
            _familyAccessReader = familyAccessReader;
        }

        public async Task<CreateFamilyResponse> Handle(
            CreateFamilyCommand command,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.Name))
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Family name is required.");

            if (command.Name.Trim().Length > 100)
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Family name cannot exceed 100 characters.");

            var existingFamilyId = await _familyAccessReader.GetFamilyIdForUserAsync(
                command.RequestedByUserId, cancellationToken);

            if (existingFamilyId.HasValue)
                throw new FamilyException(
                    FamilyErrorCode.FamilyAlreadyExists,
                    "You already have a family associated with your account. Onboarding can only be completed once.");

            string? languageCode = null;
            if (!string.IsNullOrWhiteSpace(command.PrimaryLanguageCode))
            {
                var isValid = await _languageReader.IsActiveAsync(command.PrimaryLanguageCode, cancellationToken);
                if (!isValid)
                    throw new FamilyException(
                        FamilyErrorCode.InvalidInput,
                        $"Language code '{command.PrimaryLanguageCode}' is not a supported language.");
                languageCode = command.PrimaryLanguageCode;
            }

            var familyId = FamilyId.New();
            var name = FamilyName.Create(command.Name);
            var now = DateTime.UtcNow;

            var family = FamilyAggregate.Create(familyId, name, languageCode, now);

            _dbContext.Set<FamilyAggregate>().Add(family);

            await _familyAccessGranter.GrantAccessAsync(command.RequestedByUserId, familyId.Value, cancellationToken);

            await _eventLogWriter.WriteAsync([family], cancellationToken);
            family.ClearDomainEvents();

            return new CreateFamilyResponse(familyId.Value, name.Value, languageCode, now);
        }
    }
}
