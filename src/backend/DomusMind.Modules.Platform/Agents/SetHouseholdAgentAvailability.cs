using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>BR-STOPPING-AGENTS: an adult may stop a family agent and only a manager may start it.
/// This use case is internal while the household gate covers only a subset of the family agent entry points.</summary>
internal static class SetHouseholdAgentAvailability
{
    internal sealed record Command(string Agent, bool Enabled) : ICommand<CallResult<bool>>;

    internal sealed class Handler(
        ICurrentUser currentUser, IUserFamilyAccessReader access, IHouseholdReader households, WorkQueue queue)
        : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (currentUser.UserId is not { } user) return CallResult<bool>.Failed(CallStatus.Unauthorized);
            if (await access.GetFamilyIdForUserAsync(user, cancellationToken) is not { } family
                || await households.FindMemberByAccountAsync(family, user, cancellationToken) is not { Role: "Adult" } member
                || (command.Enabled && !member.IsManager))
                return CallResult<bool>.Failed(CallStatus.Forbidden);
            if (AgentCatalogue.Find(command.Agent) is null)
                return CallResult<bool>.Failed(CallStatus.NotFound);

            await queue.SetNativeFamilyAgentDisabledAsync(family, command.Agent, !command.Enabled, user, cancellationToken);
            return CallResult<bool>.Ok(true);
        }
    }
}
