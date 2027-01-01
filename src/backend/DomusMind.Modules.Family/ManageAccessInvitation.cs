using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family;
using DomusMind.Contracts.Family;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Family.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

internal static class ManageAccessInvitation
{
    internal sealed record ManagerRecoveryRequest(string Email);
    internal sealed record ManagerRecoveryResponse(string Email, DateTime ExpiresAtUtc, string Path);

    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPut("/api/platform/families/{familyId:guid}/members/{memberId:guid}/recovery",
            async (Guid familyId, Guid memberId, ManagerRecoveryRequest request, IConfiguration configuration,
                HttpContext context, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                if (configuration["Authentication:Mode"] != "oidc-bff") return Results.NotFound();
                if (user.UserId is not { } id) return Results.Unauthorized();
                try
                {
                    var invitation = await commands.Dispatch(new ManageAccessInvitationCommand(
                        familyId, memberId, id, request.Email, Recovery: true, OperatorRecovery: true), ct);
                    context.Response.Headers.CacheControl = "no-store";
                    return Results.Ok(new ManagerRecoveryResponse(invitation!.Email, invitation.ExpiresAtUtc, "/access#" + invitation.Token));
                }
                catch (FamilyException) { return Results.Forbid(); }
                catch (ArgumentException) { return Results.BadRequest(); }
                catch (InvalidOperationException) { return Results.Conflict(); }
            }).RequireAuthorization("PlatformOperator").WithTags("Families").Produces<ManagerRecoveryResponse>();
    }

    internal sealed record ManageAccessInvitationCommand(Guid FamilyId, Guid MemberId, Guid RequestedByUserId,
        string? Email, bool Revoke = false, bool Recovery = false, bool OperatorRecovery = false) : ICommand<AccessInvitation?>;

    internal sealed class ManageAccessInvitationCommandHandler(FamilyDbContext db, IFamilyAuthorizationService authorization,
        IAuthUserRepository users, IFamilyAccessGranter grants, IEventLogWriter events, IExternalIdentityAccess access, IFamilyMutationLock mutationLock)
        : ICommandHandler<ManageAccessInvitationCommand, AccessInvitation?>
    {
        public async Task<AccessInvitation?> Handle(ManageAccessInvitationCommand command, CancellationToken cancellationToken)
        {
            if (command.Recovery)
                return await access.RecoverAsync(command.FamilyId, command.MemberId, command.RequestedByUserId,
                    command.OperatorRecovery, command.Email!, cancellationToken);
            await using var mutation = await mutationLock.BeginAsync(command.FamilyId, command.RequestedByUserId, cancellationToken);
            if (!await authorization.CanAccessFamilyAsync(command.RequestedByUserId, command.FamilyId, cancellationToken))
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this household is denied.");
            var family = await db.Set<FamilyAggregate>().Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == FamilyId.From(command.FamilyId), cancellationToken);
            if (family is null || !family.Members.Any(m => m.AuthUserId == command.RequestedByUserId && m.IsManager))
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Only household managers can invite members.");
            var member = family.Members.SingleOrDefault(m => m.Id == MemberId.From(command.MemberId))
                ?? throw new FamilyException(FamilyErrorCode.MemberNotFound, "Member was not found.");
            if (command.Revoke)
            {
                MemberAccess.RequireCanWithdraw(member, command.RequestedByUserId);
                // Only the operator can issue recovery for a sole manager.
                if (member.IsManager)
                    throw new FamilyException(FamilyErrorCode.AccessDenied, "A manager's invitation is protected.");
                if (member.AuthUserId.HasValue) await access.RevokeAsync(member.AuthUserId.Value, cancellationToken);
                await mutation.CommitAsync(cancellationToken);
                return null;
            }
            PersonDetails.RequireCanHaveAccess(member);
            var email = command.Email?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(email) || email.Length > 256 || !System.Net.Mail.MailAddress.TryCreate(email, out var address) || address.Address != email)
                throw new FamilyException(FamilyErrorCode.InvalidInput, "A valid email address is required.");
            var userId = member.AuthUserId;
            if (!userId.HasValue)
            {
                if (await users.FindByEmailAsync(email, cancellationToken) is not null)
                    throw new FamilyException(FamilyErrorCode.InvalidInput, "This email is already assigned to an account.");
                userId = Guid.NewGuid();
                await users.AddAsync(new AuthUserRecord(userId.Value, email, "", MemberId: command.MemberId), cancellationToken);
                family.LinkMemberAccount(member.Id, userId.Value, DateTime.UtcNow);
                await grants.GrantAccessAsync(userId.Value, command.FamilyId, cancellationToken);
                await events.WriteAsync([family], cancellationToken);
                family.ClearDomainEvents();
            }
            else if (member.IsManager)
            {
                // A local account can already have access before its first provider binding.
                var accounts = await users.GetStatusByIdsAsync([userId.Value], cancellationToken);
                if (MemberAccess.StatusOf(accounts.GetValueOrDefault(userId.Value)) is
                    MemberAccessStatus.Active or MemberAccessStatus.PasswordResetRequired)
                    throw new InvalidOperationException("An invitation cannot replace a manager's existing access.");
            }
            var invitation = await access.InviteAsync(userId.Value, email, cancellationToken);
            await mutation.CommitAsync(cancellationToken);
            return invitation;
        }
    }
}
