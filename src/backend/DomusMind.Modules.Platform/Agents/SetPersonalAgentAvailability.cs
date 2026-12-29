using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Internal personal-agent lifecycle command under BR-STOPPING-AGENTS. It never activates a draft.</summary>
internal static class SetPersonalAgentAvailability
{
    internal sealed record Command(Guid AgentId, Guid ExpectedRevision, bool Enabled) : ICommand<CallResult<bool>>;

    internal sealed class Handler(PlatformDbContext db, WorkQueue queue, ICurrentUser user, IUserFamilyAccessReader access,
        IHouseholdReader members, PersonalAgentRetirement retirement) : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken ct)
        {
            if (user.UserId is not { } account) return CallResult<bool>.Failed(CallStatus.Unauthorized);
            if (command.AgentId == Guid.Empty || command.ExpectedRevision == Guid.Empty)
                return CallResult<bool>.Failed(CallStatus.Invalid);
            if (await access.GetFamilyIdForUserAsync(account, ct) is not { } family)
                return CallResult<bool>.Failed(CallStatus.Forbidden);

            // Match the lock order shared by completion and the household stop command.
            await using var mutation = await db.Database.BeginTransactionAsync(ct);
            await queue.LockFamilyAdmissionAsync(family, ct);
            if (await access.GetFamilyIdForUserAsync(account, ct) != family
                || await members.FindMemberByAccountAsync(family, account, ct) is not { Role: "Adult" or "Child" } actor)
                return CallResult<bool>.Failed(CallStatus.Forbidden);

            var definition = await db.PersonalAgentDrafts.FromSqlInterpolated($"""
                SELECT * FROM platform.personal_agent_drafts
                WHERE "HouseholdId" = {family} AND "Id" = {command.AgentId} FOR UPDATE
                """).SingleOrDefaultAsync(ct);
            if (definition is null ||
                (!Owns(definition, account, actor) && !await CanManageChildAsync(definition, actor, ct)))
                return CallResult<bool>.Failed(CallStatus.NotFound);

            var retired = await retirement.IsRetiredAsync(definition.Id, ct);
            if (retired is null) return CallResult<bool>.Failed(CallStatus.Unavailable);
            if (retired.Value) return CallResult<bool>.Failed(CallStatus.NotFound);
            var superseded = await retirement.IsRevisionRetiredAsync(definition.Revision, ct);
            if (superseded is null) return CallResult<bool>.Failed(CallStatus.Unavailable);
            if (superseded.Value || definition.Revision != command.ExpectedRevision || definition.ActiveRevision != definition.Revision
                || definition.ExecutionAuthorizationId is not { } authorization
                || (command.Enabled && await queue.ReadOpenHouseholdExecutionAsync(family, ct) is null))
                return CallResult<bool>.Failed(CallStatus.Conflict);

            if (command.Enabled)
            {
                var authorizationRetired = await retirement.IsExecutionRetiredAsync(authorization, ct);
                if (authorizationRetired is null) return CallResult<bool>.Failed(CallStatus.Unavailable);
                if (definition.Paused || authorizationRetired.Value)
                {
                    if (!await retirement.RetireExecutionAsync(authorization, ct))
                        return CallResult<bool>.Failed(CallStatus.Unavailable);
                    definition.ExecutionAuthorizationId = Guid.NewGuid();
                }
            }

            var recorded = command.Enabled || await retirement.RetireExecutionAsync(authorization, ct);
            definition.Paused = !command.Enabled;
            await db.SaveChangesAsync(ct);
            if (!command.Enabled)
                await queue.CancelPersonalAgentWorkAsync(family, definition.Id, ct);
            await mutation.CommitAsync(ct);
            return recorded ? CallResult<bool>.Ok(true) : CallResult<bool>.Failed(CallStatus.Unavailable);
        }

        private static bool Owns(PersonalAgentDraft definition, Guid account, HouseholdMember actor) =>
            definition.MemberId == actor.Id && definition.OwnerAccountId == account;

        private async Task<bool> CanManageChildAsync(PersonalAgentDraft definition, HouseholdMember actor, CancellationToken ct) =>
            actor is { Role: "Adult", IsManager: true } && definition.DisclosedChildDraft
            && await members.FindMemberByAccountAsync(definition.HouseholdId, definition.OwnerAccountId, ct) is { Role: "Child" } child
            && child.Id == definition.MemberId
            && await access.GetFamilyIdForUserAsync(definition.OwnerAccountId, ct) == definition.HouseholdId;
    }
}
