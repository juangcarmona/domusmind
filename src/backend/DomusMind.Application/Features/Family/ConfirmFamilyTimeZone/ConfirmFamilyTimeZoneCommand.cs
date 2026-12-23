using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Family.ConfirmFamilyTimeZone;

public sealed record ConfirmFamilyTimeZoneCommand(Guid FamilyId, Guid UserId, string TimeZoneId)
    : ICommand<ConfirmFamilyTimeZoneResponse>;

public sealed class ConfirmFamilyTimeZoneHandler(IDomusMindDbContext db, IFamilyAuthorizationService authorization,
    IAuthUserRepository users, IFamilyTimeZoneSetupLock setupLock, IEventLogWriter events, TimeProvider clock)
    : ICommandHandler<ConfirmFamilyTimeZoneCommand, ConfirmFamilyTimeZoneResponse>
{
    public async Task<ConfirmFamilyTimeZoneResponse> Handle(ConfirmFamilyTimeZoneCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.TimeZoneId) || command.TimeZoneId.Length > 100
            || !TimeZoneInfo.TryFindSystemTimeZoneById(command.TimeZoneId, out var zone) || !zone.HasIanaId)
            throw new FamilyException(FamilyErrorCode.InvalidInput, "Provide a supported IANA household time zone.");

        await using var mutation = await setupLock.BeginAsync(command.FamilyId, command.UserId, ct);
        if (!await authorization.CanAccessFamilyAsync(command.UserId, command.FamilyId, ct))
            throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");
        var statuses = await users.GetStatusByIdsAsync([command.UserId], ct);
        if (!statuses.TryGetValue(command.UserId, out var status) || status.IsDisabled)
            throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");


        var id = FamilyId.From(command.FamilyId);
        var family = await db.Set<Domain.Family.Family>().Include(x => x.Members).SingleOrDefaultAsync(x => x.Id == id, ct)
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

public interface IFamilyTimeZoneSetupLock
{
    Task<IFamilyTimeZoneSetupTransaction> BeginAsync(Guid familyId, Guid userId, CancellationToken ct);
}

public interface IFamilyTimeZoneSetupTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}
