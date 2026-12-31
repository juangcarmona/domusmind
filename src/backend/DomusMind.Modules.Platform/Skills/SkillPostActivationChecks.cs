using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Skills;

/// <summary>Queues one local, tool-free follow-up for an exact activated revision.</summary>
internal static class SkillPostActivationChecks
{
    internal static Task EnqueueAsync(WorkQueue queue, WorkQueueOptions options, TimeProvider clock,
        string skill, Guid versionId, string digest, CancellationToken cancellationToken)
    {
        var input = new SkillWorkInput(
            SkillActions.Check, skill, versionId, digest, null, null, null,
            SkillActorKinds.Product, "post-activation-check", AutoActivation: false);
        return queue.EnqueueOrRepeatAsync(new EnqueueRequest(
            SkillWorkKinds.Decision, skill, SkillWorkPayload.Create(input),
            $"skill-check:{versionId:N}:{digest}", clock.GetUtcNow() + options.SkillWorkDeadline, options.SkillWorkMaxAttempts),
            cancellationToken);
    }
}
