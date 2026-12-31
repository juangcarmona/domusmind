using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>BR-STOPPING-AGENTS: an adult may stop a family agent and only a manager may start it.
/// This use case is internal while the household gate covers only a subset of the family agent entry points.</summary>
internal static class SetHouseholdAgentAvailability
{
    internal sealed record Command(string? Agent, bool Enabled, bool All = false) : ICommand<CallResult<bool>>;

    internal sealed class Handler(
        ICurrentUser currentUser, IUserFamilyAccessReader access, IHouseholdReader households, WorkQueue queue,
        IScheduledMaintenance? maintenance = null)
        : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (currentUser.UserId is not { } user) return CallResult<bool>.Failed(CallStatus.Unauthorized);
            if (await access.GetFamilyIdForUserAsync(user, cancellationToken) is not { } family
                || await households.FindMemberByAccountAsync(family, user, cancellationToken) is not { Role: "Adult" } member
                || (command.Enabled && !member.IsManager))
                return CallResult<bool>.Failed(CallStatus.Forbidden);
            if (command.All == (command.Agent is not null))
                return CallResult<bool>.Failed(CallStatus.Invalid);
            if (!command.All && AgentCatalogue.Find(command.Agent!) is null)
                return CallResult<bool>.Failed(CallStatus.NotFound);

            var agents = command.All ? AgentCatalogue.Names : [command.Agent!];
            var recorded = await queue.SetNativeFamilyAgentsDisabledAsync(family, agents, !command.Enabled, user, cancellationToken,
                includePersonalAgents: command.All);
            if (recorded && command is { All: true, Enabled: false } && maintenance is not null) await maintenance.StopAsync(family, cancellationToken);
            return recorded ? CallResult<bool>.Ok(true) : CallResult<bool>.Failed(CallStatus.Unavailable);
        }
    }
}
