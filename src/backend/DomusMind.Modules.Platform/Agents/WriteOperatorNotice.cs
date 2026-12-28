using System.Text.RegularExpressions;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Skills;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// The agents host tells the operator about a skill version while it applies skill work. Only skill work may write a notice. The
/// notice carries the version, the digest and the reach codes; the core derives the audience that may decide, so the host cannot widen it.
/// </summary>
internal static partial class WriteOperatorNotice
{
    public const int MaxReasons = 20;

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapPost("/operator-notices", async (
                Guid id, HttpContext http, OperatorNoticeRequest body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(http.AgentPrincipal(), body), cancellationToken)).ToHttp(_ => Results.Ok()))
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

    [GeneratedRegex("^[0-9a-f]{64}$", RegexOptions.CultureInvariant)]
    private static partial Regex Digest();

    [GeneratedRegex("^[a-z0-9_]{1,32}(:[a-z0-9 ]{1,32})?$", RegexOptions.CultureInvariant)]
    private static partial Regex Reason();

    internal sealed record Command(AgentPrincipal Principal, OperatorNoticeRequest Notice) : ICommand<CallResult<bool>>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
        {
            var notice = instance.Notice;
            var errors = new List<string>();
            if (!OperatorNoticeKinds.All.Contains(notice.Kind)) errors.Add("notice.kind_unknown");
            if (notice.Reach is not ("Small" or "Wide")) errors.Add("notice.reach_unknown");
            if (notice.VersionId == Guid.Empty) errors.Add("notice.version_required");
            if (notice.Digest is null || !Digest().IsMatch(notice.Digest)) errors.Add("notice.digest_invalid");
            if (notice.Reasons is null || notice.Reasons.Count > MaxReasons || notice.Reasons.Any(r => r is null || !Reason().IsMatch(r))) errors.Add("notice.reasons_invalid");
            if (notice.Kind is OperatorNoticeKinds.SkillUnverified or OperatorNoticeKinds.SkillPostCheckUnverified && (notice.Reach != "Wide" ||
                notice.Reasons is not [OperatorNoticeKinds.VerificationUnavailable]))
                errors.Add("notice.unverified_metadata_invalid");
            return Task.FromResult(errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]));
        }
    }

    internal sealed class Handler(
        OperatorNotices notices, PlatformDbContext db, WorkQueue queue, TimeProvider clock, IOptions<WorkQueueOptions> options) : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (!SkillWorkKinds.Is(command.Principal.Kind)) return CallResult<bool>.Failed(CallStatus.Forbidden);
            if (command.Principal.Kind == SkillWorkKinds.Decision &&
                await queue.GetAsync(new WorkItemId(command.Principal.ItemId), cancellationToken) is { } item &&
                SkillWorkPayload.Read(item.Payload).Action == SkillActions.PreviewRollback)
                return CallResult<bool>.Failed(CallStatus.Forbidden);

            var notice = command.Notice;
            var autoActivated = notice.Kind == OperatorNoticeKinds.SkillAutoActivated;
            if ((autoActivated || notice.Kind == OperatorNoticeKinds.SkillUnverified) &&
                command.Principal.Kind != SkillWorkKinds.Proposal)
                return CallResult<bool>.Failed(CallStatus.Forbidden);

            if (notice.Kind == OperatorNoticeKinds.SkillPostCheckUnverified &&
                !await MatchesPostActivationCheckAsync(command.Principal, notice, cancellationToken))
                return CallResult<bool>.Failed(CallStatus.Forbidden);

            await using var transaction = autoActivated ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
            await notices.WriteAsync(notice.Kind, command.Principal.Agent, notice.VersionId, notice.Digest, notice.Reach, notice.Reasons, cancellationToken);
            if (transaction is not null)
            {
                await SkillPostActivationChecks.EnqueueAsync(queue, options.Value, clock, command.Principal.Agent,
                    notice.VersionId, notice.Digest, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            return CallResult<bool>.Ok(true);
        }

        private async Task<bool> MatchesPostActivationCheckAsync(AgentPrincipal principal, OperatorNoticeRequest notice,
            CancellationToken cancellationToken)
        {
            if (principal.Kind != SkillWorkKinds.Decision ||
                await queue.GetAsync(new WorkItemId(principal.ItemId), cancellationToken) is not { } work)
                return false;

            var input = SkillWorkPayload.Read(work.Payload);
            return input is { Action: SkillActions.Check, ActorKind: SkillActorKinds.Product }
                && input.VersionId == notice.VersionId && input.Digest == notice.Digest;
        }
    }
}
