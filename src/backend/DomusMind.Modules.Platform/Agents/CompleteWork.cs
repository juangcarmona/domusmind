using System.Security.Claims;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.ModelGateway.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;
using DomusMind.Modules.Platform.Skills;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Records the answer of the current claim. Repeating the call for the same generation changes nothing and is a 200.</summary>
internal static class CompleteWork
{
    public const int MaxAnswerLength = AgentLimits.MaxAnswerLength;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapPost("/complete", async (
                Guid id, HttpContext http, CompleteWorkRequest body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(http.AgentPrincipal(), body.Answer, body.SkillReview, body.SkillRollback, body.Shopping, body.Plan), cancellationToken))
                    .ToHttp(_ => Results.Ok()))
            .NeedsNoTool("Ends the claimed item with its result.")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(AgentPrincipal Principal, string Answer, SkillReviewEvidence? SkillReview = null,
        SkillRollbackPoint? SkillRollback = null, ShoppingAddition? Shopping = null, ChatPlanOffer? Plan = null) : ICommand<CallResult<bool>>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(instance.Answer)) errors.Add("work.answer_required");
            else if (instance.Answer.Length > MaxAnswerLength) errors.Add("work.answer_too_long");
            if (instance.SkillReview is { } review && !SkillReview.IsWellFormed(review))
                errors.Add("work.skill_review_invalid");
            if (instance.SkillRollback is { } rollback && (instance.SkillReview is not null ||
                rollback.VersionId == Guid.Empty || rollback.ActiveVersionId == Guid.Empty || rollback.VersionId == rollback.ActiveVersionId ||
                rollback.Number < 1 || !SkillReview.IsValidDigest(rollback.Digest)))
                errors.Add("work.skill_rollback_invalid");
            return Task.FromResult(errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]));
        }
    }

    internal sealed class Handler(
        WorkQueue queue, IModelAnswers modelAnswers, PlatformDbContext db, TimeProvider clock, IOptions<WorkQueueOptions> options,
        TelegramPlanning? telegram = null, PersonalAgentWorkAdmission? personalAgents = null, OperatorNodeAdmission? operatorNodes = null,
        IOperatorNodeExecutionAccess? executions = null, ChatActions? actions = null) : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            var itemId = command.Principal.ItemId;
            var generation = command.Principal.Generation;
            if ((command.Shopping is not null || command.Plan is not null) &&
                (actions is null || command.Shopping is not null && command.Plan is not null
                || !command.Principal.MayUse(command.Plan is null ? ToolNames.AddShopping : TelegramToolNames.OfferPlan)
                || command.Principal.Kind != AgentRequestPayload.Kind || command.Principal.RootId != itemId
                || command.SkillReview is not null || command.SkillRollback is not null))
                return CallResult<bool>.Failed(CallStatus.Forbidden);
            if (command.SkillReview is { } review)
                return await CompleteWithSkillReviewAsync(command, review, cancellationToken);
            if (command.SkillRollback is not null || command.Answer == SkillWorkOutcomes.RollbackPreview && command.Principal.Kind == SkillWorkKinds.Decision)
                return await CompleteWithRollbackPreviewAsync(command, cancellationToken);

            if (command.Principal.Kind == TelegramPlanningWork.Kind)
            {
                if (telegram is null) return CallResult<bool>.Failed(CallStatus.Conflict);
                var completed = await telegram.CompleteAsync(new WorkItemId(itemId), generation, command.Answer, cancellationToken);
                return completed == LeaseResult.Stale ? CallResult<bool>.Failed(CallStatus.Conflict) : CallResult<bool>.Ok(true);
            }
            var answer = command.Answer;
            if (command.Principal.Kind is IsolatedNodeWork.Kind or RepositoryPreparationWork.Kind or RepositoryApplicationWork.Kind)
            {
                var execution = executions is null ? null : await executions.ReadAsync(command.Principal.RootId, command.Principal.MemberId, cancellationToken);
                if (execution is not { State: "Succeeded", ProcessStopped: true, Interpretation: not null }
                    || operatorNodes is null || !await operatorNodes.AuthorizedAsync(itemId, generation, cancellationToken))
                    return CallResult<bool>.Failed(CallStatus.Conflict);
                // The node's accounted artifact owns the answer. A host-supplied completion cannot replace it.
                answer = execution.Interpretation;
            }
            // Who answered is what the core recorded for the model calls of this claim, never what the host says (ADR-0022 decision 3).
            var origin = await modelAnswers.LastAnswerAsync(itemId, generation, cancellationToken);
            if (command.Principal.Kind == RepositoryApplicationWork.Kind && origin is not null)
                return CallResult<bool>.Failed(CallStatus.Conflict);
            if (command.Principal.Kind is (IsolatedNodeWork.Kind or RepositoryPreparationWork.Kind) && (origin is null || origin.IsStub))
                return CallResult<bool>.Failed(CallStatus.Conflict);
            var outcome = AgentRequestPayload.Outcome(
                answer, origin?.Endpoint, origin is null ? null : origin.IsStub ? AnsweredByKinds.Stub : AnsweredByKinds.Real);
            var id = new WorkItemId(itemId);
            if (command.Shopping is not null || command.Plan is not null)
                return await actions!.CompleteAsync(command.Principal, command.Shopping, command.Plan, outcome, cancellationToken);
            if (command.Principal.Kind == PersonalAgentWork.Kind)
            {
                var personal = personalAgents is null ? LeaseResult.Stale
                    : await personalAgents.CompleteAsync(id, generation, outcome, cancellationToken);
                return personal == LeaseResult.Stale ? CallResult<bool>.Failed(CallStatus.Conflict) : CallResult<bool>.Ok(true);
            }

            if (command.Principal.Kind == OperatorNodeWork.Kind &&
                (operatorNodes is null || !await operatorNodes.AuthorizedAsync(itemId, generation, cancellationToken)))
                return CallResult<bool>.Failed(CallStatus.Conflict);

            var result = command.Principal.Kind == SkillWorkKinds.Decision && command.Answer == SkillWorkOutcomes.Applied
                ? await CompleteSkillDecisionAsync(id, generation, outcome, cancellationToken)
                : await queue.CompleteAsync(id, generation, outcome, cancellationToken);
            return result == LeaseResult.Stale ? CallResult<bool>.Failed(CallStatus.Conflict) : CallResult<bool>.Ok(true);
        }

        private async Task<CallResult<bool>> CompleteWithRollbackPreviewAsync(Command command, CancellationToken cancellationToken)
        {
            var principal = command.Principal;
            if (principal.Kind != SkillWorkKinds.Decision || command.Answer != SkillWorkOutcomes.RollbackPreview)
                return CallResult<bool>.Failed(CallStatus.Forbidden);

            var id = new WorkItemId(principal.ItemId);
            var item = await queue.GetAsync(id, cancellationToken);
            if (item is null || SkillWorkPayload.Read(item.Payload) is not { Action: SkillActions.PreviewRollback, ActorKind: SkillActorKinds.Operator })
                return CallResult<bool>.Failed(CallStatus.Conflict);

            var outcome = JsonSerializer.Serialize(new { answer = command.Answer, skillRollback = command.SkillRollback }, Json);
            var result = await queue.CompleteAsync(id, principal.Generation, outcome, cancellationToken);
            return result == LeaseResult.Stale ? CallResult<bool>.Failed(CallStatus.Conflict) : CallResult<bool>.Ok(true);
        }

        private async Task<CallResult<bool>> CompleteWithSkillReviewAsync(
            Command command, SkillReviewEvidence review, CancellationToken cancellationToken)
        {
            var principal = command.Principal;
            if (principal.Kind != SkillWorkKinds.Proposal || !review.AllPass ||
                command.Answer is not (SkillWorkOutcomes.Waiting or SkillWorkOutcomes.Activated))
                return CallResult<bool>.Failed(CallStatus.Forbidden);

            var id = new WorkItemId(principal.ItemId);
            var expectedNotice = command.Answer == SkillWorkOutcomes.Waiting
                ? OperatorNoticeKinds.SkillWaiting : OperatorNoticeKinds.SkillAutoActivated;
            var notice = await db.OperatorNotices.AsNoTracking().SingleOrDefaultAsync(
                n => n.Kind == expectedNotice && n.Skill == principal.Agent && n.VersionId == review.VersionId && n.Sha256 == review.Digest,
                cancellationToken);
            var item = await queue.GetAsync(id, cancellationToken);
            if (notice is null || item is null || !SkillReview.Matches(SkillWorkPayload.Read(item.Payload), notice, review))
                return CallResult<bool>.Failed(CallStatus.Conflict);

            var result = await queue.CompleteAsync(id, principal.Generation, SkillReview.WriteOutcome(command.Answer, review), cancellationToken);
            return result == LeaseResult.Stale ? CallResult<bool>.Failed(CallStatus.Conflict) : CallResult<bool>.Ok(true);
        }

        private async Task<LeaseResult> CompleteSkillDecisionAsync(
            WorkItemId id, int generation, string outcome, CancellationToken cancellationToken)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var result = await queue.CompleteAsync(id, generation, outcome, cancellationToken);
            if (result == LeaseResult.Applied && await queue.GetAsync(id, cancellationToken) is { } item)
            {
                var decision = SkillWorkPayload.Read(item.Payload);
                if (decision is
                    {
                        Action: SkillActions.Approve,
                        ActorKind: SkillActorKinds.Operator or SkillActorKinds.Manager,
                        VersionId: { } versionId,
                        Digest: { } digest,
                    })
                    await SkillPostActivationChecks.EnqueueAsync(queue, options.Value, clock, item.Agent, versionId, digest, cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
    }
}
