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
using Microsoft.EntityFrameworkCore;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

internal static class UpdateFamilySettings
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPut("/api/families/{familyId:guid}/settings", async (Guid familyId, UpdateFamilySettingsRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(new UpdateFamilySettingsCommand(familyId, currentUser.UserId.Value, request.Name, request.PrimaryLanguageCode,
                    request.FirstDayOfWeek, request.DateFormatPreference, request.TimeZoneId), ct);
                return Results.Ok(response);
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record UpdateFamilySettingsCommand(
        Guid FamilyId,
        Guid RequestedByUserId,
        string Name,
        string? PrimaryLanguageCode,
        string? FirstDayOfWeek,
        string? DateFormatPreference,
        string? TimeZoneId = null) : ICommand<UpdateFamilySettingsResponse>;

    internal sealed class UpdateFamilySettingsCommandHandler
        : ICommandHandler<UpdateFamilySettingsCommand, UpdateFamilySettingsResponse>
    {
        private static readonly HashSet<string> ValidDaysOfWeek = new(StringComparer.OrdinalIgnoreCase)
        {
            "monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday",
        };

        private static readonly HashSet<string> ValidDateFormats = new(StringComparer.Ordinal)
        {
            "dd/MM/yyyy", "MM/dd/yyyy", "yyyy-MM-dd", "d/M/yyyy", "M/d/yyyy",
        };

        private readonly FamilyDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly ISupportedLanguageReader _languageReader;

        public UpdateFamilySettingsCommandHandler(
            FamilyDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            ISupportedLanguageReader languageReader)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _languageReader = languageReader;
        }

        public async Task<UpdateFamilySettingsResponse> Handle(
            UpdateFamilySettingsCommand command,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.Name))
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Family name is required.");

            if (command.Name.Trim().Length > 100)
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Family name cannot exceed 100 characters.");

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

            if (command.FirstDayOfWeek is not null && !ValidDaysOfWeek.Contains(command.FirstDayOfWeek))
                throw new FamilyException(
                    FamilyErrorCode.InvalidInput,
                    $"'{command.FirstDayOfWeek}' is not a valid day of week.");

            if (command.DateFormatPreference is not null && !ValidDateFormats.Contains(command.DateFormatPreference))
                throw new FamilyException(
                    FamilyErrorCode.InvalidInput,
                    $"'{command.DateFormatPreference}' is not a supported date format.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);

            if (!canAccess)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

            var family = await _dbContext.Set<FamilyAggregate>()
                .Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == FamilyId.From(command.FamilyId), cancellationToken);

            if (family is null)
                throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family was not found.");

            var requestingMember = family.Members.SingleOrDefault(m => m.AuthUserId == command.RequestedByUserId);
            if (requestingMember is null || !requestingMember.IsManager || requestingMember.Role.Value != "Adult")
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Only household managers can edit household settings.");

            if (command.TimeZoneId is not null &&
                (command.TimeZoneId.Length > 100 || !TimeZoneInfo.TryFindSystemTimeZoneById(command.TimeZoneId, out var zone) || !zone.HasIanaId))
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Provide a supported IANA household time zone.");

            var name = FamilyName.Create(command.Name);
            var now = DateTime.UtcNow;

            family.UpdateSettings(name, languageCode, command.FirstDayOfWeek, command.DateFormatPreference, now, command.TimeZoneId);

            await _eventLogWriter.WriteAsync([family], cancellationToken);
            family.ClearDomainEvents();

            return new UpdateFamilySettingsResponse(
                family.Id.Value,
                family.Name.Value,
                family.PrimaryLanguageCode,
                family.FirstDayOfWeek,
                family.DateFormatPreference,
                family.TimeZoneId);
        }
    }
}
