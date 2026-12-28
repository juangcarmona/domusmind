using System.Text.RegularExpressions;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Skills;

/// <summary>
/// The platform operator, or a household manager when the core's record shows only the family is affected, approves or rejects a waiting
/// skill version (BR-SKILL-ACTIVATION). The core checks the role and the version it recorded, then queues the decision as work; the host
/// reads the exact version, digest and evaluation again before it applies anything. Someone else changes nothing.
/// </summary>
internal static partial class DecideSkillVersion
{
    public const string Approve = "approve";
    public const string Reject = "reject";

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/platform/skill-versions/{versionId:guid}/decision", async (
                Guid versionId, SkillDecisionBody body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(versionId, body.Digest, body.Decision), cancellationToken))
                    .ToHttp(queued => Results.Accepted(uri: null, queued)))
            .RequireAuthorization()
            .WithTags("Platform skills")
            .Produces<ProposedSkillResponse>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    [GeneratedRegex("^[0-9a-f]{64}$", RegexOptions.CultureInvariant)]
    private static partial Regex Digest();

    internal sealed record Command(Guid VersionId, string Digest, string Decision) : ICommand<CallResult<ProposedSkillResponse>>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
        {
            var errors = new List<string>();
            if (instance.Decision is not (Approve or Reject)) errors.Add("skill_decision.decision_unknown");
            if (instance.Digest is null || !Digest().IsMatch(instance.Digest)) errors.Add("skill_decision.digest_invalid");
            return Task.FromResult(errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]));
        }
    }

    internal sealed class Handler(
        ICurrentUser currentUser,
        IPlatformOperators operators,
        IHouseholdManagers managers,
        OperatorNotices notices,
        WorkQueue queue,
        TimeProvider clock,
        IOptions<WorkQueueOptions> options) : ICommandHandler<Command, CallResult<ProposedSkillResponse>>
    {
        public async Task<CallResult<ProposedSkillResponse>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (currentUser.UserId is not { } user) return CallResult<ProposedSkillResponse>.Failed(CallStatus.Unauthorized);

            var isOperator = operators.IsOperator(user);
            var notice = await notices.FindWaitingAsync(command.VersionId, cancellationToken);
            // A manager decides only what the core recorded as family-only; anyone else learns nothing about the version.
            if (!isOperator && (notice is null || notice.Audience != ReachAudience.Family || !await managers.IsManagerAsync(user, cancellationToken)))
                return CallResult<ProposedSkillResponse>.Failed(CallStatus.Forbidden);
            if (notice is null) return CallResult<ProposedSkillResponse>.Failed(CallStatus.NotFound);
            if (!string.Equals(notice.Sha256, command.Digest, StringComparison.Ordinal)) return CallResult<ProposedSkillResponse>.Failed(CallStatus.Conflict);

            var action = command.Decision == Approve ? SkillActions.Approve : SkillActions.Reject;
            var input = new SkillWorkInput(
                action, notice.Skill, command.VersionId, command.Digest, null, null, null,
                isOperator ? SkillActorKinds.Operator : SkillActorKinds.Manager, user.ToString(), AutoActivation: false);
            var settings = options.Value;
            var id = await queue.EnqueueAsync(
                new EnqueueRequest(
                    SkillWorkKinds.Decision, notice.Skill, SkillWorkPayload.Create(input),
                    $"skill-decision:{command.VersionId:N}:{command.Digest}:{action}:{user:N}",
                    clock.GetUtcNow() + settings.SkillWorkDeadline, settings.SkillWorkMaxAttempts),
                cancellationToken);
            return CallResult<ProposedSkillResponse>.Ok(new ProposedSkillResponse(id.Value, AgentRequestStatuses.Queued));
        }
    }
}

/// <summary>The POST body of a decision: the digest the person reviewed and approve or reject.</summary>
internal sealed record SkillDecisionBody(string Digest, string Decision);
