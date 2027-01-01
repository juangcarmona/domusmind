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

internal static class ConfirmFamilyTimeZone
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPut("/api/families/{familyId:guid}/settings/time-zone", async (Guid familyId, ConfirmFamilyTimeZoneRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(new ConfirmFamilyTimeZoneCommand(familyId, currentUser.UserId.Value, request.TimeZoneId), ct);
                return Results.Ok(response);
            }
            catch (FamilyException ex) when (ex.Code == FamilyErrorCode.InvalidInput)
            {
                return Results.BadRequest(new { code = "invalid_household_time_zone", error = ex.Message });
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record ConfirmFamilyTimeZoneCommand(Guid FamilyId, Guid UserId, string TimeZoneId)
        : ICommand<ConfirmFamilyTimeZoneResponse>;

    internal sealed class ConfirmFamilyTimeZoneHandler(FamilyDbContext db, IFamilyAuthorizationService authorization,
        IAuthUserRepository users, IFamilyMutationLock mutationLock, IEventLogWriter events, TimeProvider clock)
        : ICommandHandler<ConfirmFamilyTimeZoneCommand, ConfirmFamilyTimeZoneResponse>
    {
        public async Task<ConfirmFamilyTimeZoneResponse> Handle(ConfirmFamilyTimeZoneCommand command, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(command.TimeZoneId) || command.TimeZoneId.Length > 100
                || !TimeZoneInfo.TryFindSystemTimeZoneById(command.TimeZoneId, out var zone) || !zone.HasIanaId)
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Provide a supported IANA household time zone.");

            await using var mutation = await mutationLock.BeginAsync(command.FamilyId, command.UserId, ct);
            if (!await authorization.CanAccessFamilyAsync(command.UserId, command.FamilyId, ct))
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");
            var statuses = await users.GetStatusByIdsAsync([command.UserId], ct);
            if (!statuses.TryGetValue(command.UserId, out var status) || status.IsDisabled)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");


            var id = FamilyId.From(command.FamilyId);
            var family = await db.Set<FamilyAggregate>().Include(x => x.Members).SingleOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family was not found.");
            if (!family.Members.Any(x => x.AuthUserId == command.UserId && x.IsManager && x.Role.Value == "Adult"))
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Only household managers can confirm the household time zone.");

            if (!family.TryInitializeTimeZone(command.TimeZoneId, clock.GetUtcNow().UtcDateTime))
                throw new FamilyException(FamilyErrorCode.TimeZoneAlreadyConfigured, "The household already has a different time zone.");

            await events.WriteAsync([family], ct);
            family.ClearDomainEvents();
            await mutation.CommitAsync(ct);
            return new(command.TimeZoneId);
        }
    }
}
