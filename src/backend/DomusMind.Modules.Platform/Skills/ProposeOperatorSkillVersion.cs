using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Skills;

/// <summary>A platform operator can queue skill text for independent verification under UC-CHANGE-AGENT-SKILL.</summary>
internal static class ProposeOperatorSkillVersion
{
    public static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/platform/skills/{skill}/proposals", async (
                string skill, ProposeSkillVersionRequest body, [FromHeader(Name = "Idempotency-Key")] Guid? key,
                ICommandDispatcher dispatcher, CancellationToken ct) =>
                (await dispatcher.Dispatch(new Submit(skill, body, key), ct))
                    .ToHttp(queued => Results.Accepted($"/api/platform/skill-proposals/{queued.Id}", queued)))
            .RequireAuthorization().WithTags("Platform skills")
            .Produces<ProposedSkillResponse>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status403Forbidden);
    }

    internal sealed record Submit(string Skill, ProposeSkillVersionRequest Proposal, Guid? Key) : ICommand<CallResult<ProposedSkillResponse>>;
    internal sealed class Validator : IValidator<Submit>
    {
        public Task<ValidationResult> Validate(Submit command, CancellationToken cancellationToken) =>
            Task.FromResult(AgentCatalogue.Find(command.Skill) is null
                ? ValidationResult.Failure("skill.unknown")
                : SkillProposalValidation.Validate(command.Proposal));
    }

    internal sealed class SubmitHandler(
        ICurrentUser currentUser, IPlatformOperators operators, WorkQueue queue, TimeProvider clock, IOptions<WorkQueueOptions> options)
        : ICommandHandler<Submit, CallResult<ProposedSkillResponse>>
    {
        public async Task<CallResult<ProposedSkillResponse>> Handle(Submit command, CancellationToken cancellationToken)
        {
            if (currentUser.UserId is not { } user) return CallResult<ProposedSkillResponse>.Failed(CallStatus.Unauthorized);
            if (!operators.IsOperator(user)) return CallResult<ProposedSkillResponse>.Failed(CallStatus.Forbidden);

            var proposal = command.Proposal;
            var input = new SkillWorkInput(
                SkillActions.Propose, command.Skill, null, null, proposal.Format, proposal.Content, proposal.Summary,
                SkillActorKinds.Operator, user.ToString(), AutoActivation: false);
            var payload = SkillWorkPayload.Create(input);
            var key = command.Key ?? Guid.NewGuid();
            var settings = options.Value;
            var id = await queue.EnqueueAsync(
                new EnqueueRequest(SkillWorkKinds.Proposal, command.Skill, payload, $"operator-skill-proposal:{user:N}:{key:N}",
                    clock.GetUtcNow() + settings.SkillWorkDeadline, settings.SkillWorkMaxAttempts),
                cancellationToken);
            return CallResult<ProposedSkillResponse>.Ok(new ProposedSkillResponse(id.Value, AgentRequestStatuses.Queued));
        }
    }
}
