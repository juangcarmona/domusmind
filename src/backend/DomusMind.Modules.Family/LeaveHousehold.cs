using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family;
using DomusMind.Contracts.Family;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Family.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DomusMind.Modules.Family;

internal static class LeaveHousehold
{
    internal sealed record Confirmation(Guid Token, int Step);
    internal sealed record Command(Guid FamilyId, Guid UserId, Confirmation? Prompt, bool Cancel) : ICommand<Guid?>;

    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/families/{familyId:guid}/leave").RequireAuthorization().WithTags("Families");
        group.MapPost("", (Guid familyId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            RunAsync(familyId, user, commands, null, false, ct)).Produces<Guid>().Produces(400).Produces(403);
        group.MapPut("", (Guid familyId, Confirmation prompt, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            RunAsync(familyId, user, commands, prompt, false, ct)).Produces<Guid>().Produces(204).Produces(400).Produces(403);
        group.MapDelete("", (Guid familyId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            RunAsync(familyId, user, commands, null, true, ct)).Produces(204).Produces(403);
    }

    private static async Task<IResult> RunAsync(Guid familyId, ICurrentUser user, ICommandDispatcher commands,
        Confirmation? prompt, bool cancel, CancellationToken ct)
    {
        if (!user.IsAuthenticated || user.UserId is not { } id) return Results.Unauthorized();
        try
        {
            var next = await commands.Dispatch(new Command(familyId, id, prompt, cancel), ct);
            return next is null ? Results.NoContent() : Results.Ok(next.Value);
        }
        catch (FamilyException ex)
        {
            return FamilyEndpointErrors.Result(ex);
        }
    }

    internal sealed class Handler(FamilyDbContext db, IFamilyAuthorizationService authorization,
        IAuthUserRepository accounts, IDepartureAccess access) : ICommandHandler<Command, Guid?>
    {
        public async Task<Guid?> Handle(Command command, CancellationToken ct)
        {
            if (!await authorization.CanAccessFamilyAsync(command.UserId, command.FamilyId, ct))
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            // Serialize attempts, cancellation and changes to the manager flags for this household.
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM family.family_members WHERE family_id = {command.FamilyId} ORDER BY id FOR UPDATE", ct);
            var family = await db.Families.AsNoTracking().Include(f => f.Members)
                .SingleAsync(f => f.Id == FamilyId.From(command.FamilyId), ct);
            var member = family.Members.SingleOrDefault(m => m.AuthUserId == command.UserId);
            if (member is null || await access.ActiveVersionAsync(command.UserId, ct) is not { } version)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Active membership is required.");

            var departures = db.Set<Departure>();
            var current = await departures.FindAsync([member.Id.Value], ct);
            if (command.Cancel)
            {
                if (current is not null) departures.Remove(current);
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return null;
            }

            var managers = family.Members.Where(m => m.IsManager && m.AuthUserId.HasValue)
                .Select(m => m.AuthUserId!.Value).ToList();
            if (member.IsManager || !(await accounts.GetStatusByIdsAsync(managers, ct)).Values
                    .Any(account => MemberAccess.StatusOf(account) == MemberAccessStatus.Active))
                throw new FamilyException(FamilyErrorCode.InvalidInput, "Resign first and keep a manager with active access.");

            if (command.Prompt is null)
            {
                if (current is not null) departures.Remove(current);
                current = new Departure { MemberId = member.Id.Value, SessionVersion = version, Step = 1 };
                departures.Add(current);
            }
            else
            {
                if (current is null || current.SessionVersion != version ||
                    current.Token != command.Prompt.Token || current.Step != command.Prompt.Step)
                    throw InvalidPrompt();

                if (current.Step == 3)
                {
                    departures.Remove(current);
                    if (!await access.DisableAsync(command.UserId, version, tx.GetDbTransaction(), ct))
                        throw InvalidPrompt();
                    await db.SaveChangesAsync(ct);
                    await tx.CommitAsync(ct);
                    return null;
                }
                current.Step++;
            }

            current.Token = Guid.NewGuid();
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return current.Token;
        }

        private static FamilyException InvalidPrompt() =>
            new(FamilyErrorCode.InvalidInput, "Start the departure confirmations again.");
    }
}
