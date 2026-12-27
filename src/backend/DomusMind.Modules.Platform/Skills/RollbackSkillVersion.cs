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
/// The platform operator returns a skill to an earlier stored version (BR-SKILL-ACTIVATION). Only the operator may: a household manager
/// may approve a family-only change but not undo one. The core checks the role and queues the rollback as work; the host reads the
/// version, digest and state again and touches nothing but which version is active.
/// </summary>
internal static partial class RollbackSkillVersion
{
    public static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/platform/skills/{skill}/rollback-preview", async (
                string skill, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Preview(skill), cancellationToken))
                    .ToHttp(queued => Results.Accepted(uri: null, queued)))
            .RequireAuthorization()
            .WithTags("Platform skills")
            .Produces<ProposedSkillResponse>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        routes.MapPost("/api/platform/skills/{skill}/rollback", async (
                string skill, SkillRollbackBody body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(skill, body.VersionId, body.Digest, body.ExpectedActiveVersionId), cancellationToken))
                    .ToHttp(queued => Results.Accepted(uri: null, queued)))
            .RequireAuthorization()
            .WithTags("Platform skills")
            .Produces<ProposedSkillResponse>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
    }

    [GeneratedRegex("^[0-9a-f]{64}$", RegexOptions.CultureInvariant)]
    private static partial Regex Digest();

    [GeneratedRegex("^[A-Za-z0-9-]{1,64}$", RegexOptions.CultureInvariant)]
    private static partial Regex SkillName();

    internal sealed record Preview(string Skill) : ICommand<CallResult<ProposedSkillResponse>>;

    internal sealed record Command(string Skill, Guid VersionId, string Digest, Guid? ExpectedActiveVersionId = null)
        : ICommand<CallResult<ProposedSkillResponse>>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
        {
            var errors = new List<string>();
            if (!SkillName().IsMatch(instance.Skill)) errors.Add("skill_rollback.skill_invalid");
            if (instance.VersionId == Guid.Empty) errors.Add("skill_rollback.version_required");
            if (instance.ExpectedActiveVersionId == Guid.Empty) errors.Add("skill_rollback.active_version_invalid");
            if (instance.Digest is null || !Digest().IsMatch(instance.Digest)) errors.Add("skill_rollback.digest_invalid");
            return Task.FromResult(errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]));
        }
    }

    internal sealed class Handler(
        ICurrentUser currentUser,
        IPlatformOperators operators,
        WorkQueue queue,
        TimeProvider clock,
        IOptions<WorkQueueOptions> options) : ICommandHandler<Command, CallResult<ProposedSkillResponse>>,
        ICommandHandler<Preview, CallResult<ProposedSkillResponse>>
    {
        public Task<CallResult<ProposedSkillResponse>> Handle(Command command, CancellationToken cancellationToken) =>
            EnqueueAsync(SkillActions.Rollback, command.Skill, command.VersionId, command.Digest, command.ExpectedActiveVersionId, cancellationToken);

        public Task<CallResult<ProposedSkillResponse>> Handle(Preview preview, CancellationToken cancellationToken) =>
            EnqueueAsync(SkillActions.PreviewRollback, preview.Skill, null, null, null, cancellationToken);

        private async Task<CallResult<ProposedSkillResponse>> EnqueueAsync(string action, string skill, Guid? versionId,
            string? digest, Guid? expectedActiveVersionId, CancellationToken cancellationToken)
        {
            if (currentUser.UserId is not { } user) return CallResult<ProposedSkillResponse>.Failed(CallStatus.Unauthorized);
            if (!operators.IsOperator(user)) return CallResult<ProposedSkillResponse>.Failed(CallStatus.Forbidden);
            if (!SkillName().IsMatch(skill)) return CallResult<ProposedSkillResponse>.Failed(CallStatus.Invalid);

            var input = new SkillWorkInput(
                action, skill, versionId, digest, null, null, null,
                SkillActorKinds.Operator, user.ToString(), AutoActivation: false, expectedActiveVersionId);
            var settings = options.Value;
            // Every request is its own item: returning to the same version twice, with other changes between, is two rollbacks.
            var id = await queue.EnqueueAsync(
                new EnqueueRequest(
                    SkillWorkKinds.Decision, skill, SkillWorkPayload.Create(input), $"skill-rollback:{Guid.NewGuid():N}",
                    clock.GetUtcNow() + settings.SkillWorkDeadline, settings.SkillWorkMaxAttempts),
                cancellationToken);
            return CallResult<ProposedSkillResponse>.Ok(new ProposedSkillResponse(id.Value, AgentRequestStatuses.Queued));
        }
    }
}

/// <summary>The POST body of a rollback: the earlier version and the digest the operator reviewed.</summary>
internal sealed record SkillRollbackBody(Guid VersionId, string Digest, Guid? ExpectedActiveVersionId);
