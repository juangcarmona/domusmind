using System.Security.Cryptography;
using System.Text;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Skills;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// An agent proposes a new version of a skill it uses (UC-CHANGE-AGENT-SKILL, ADR-0022 decision 9). The core checks the principal it derived
/// from the stored item, takes nothing but the format, the text and the summary from the body, and queues the proposal as work for the
/// agents host. The host stores it inactive, verifies it and settles it by the activation policy; this route can activate nothing.
/// </summary>
internal static class ProposeSkillVersion
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapPost("/skills/{skill}/proposals", async (
                Guid id, string skill, HttpContext http, ProposeSkillVersionRequest body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(http.AgentPrincipal(), skill, body.Format, body.Content, body.Summary), cancellationToken))
                    .ToHttp(queued => Results.Accepted(uri: null, queued)))
            .Produces<ProposedSkillResponse>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(AgentPrincipal Principal, string Skill, string Format, string Content, string Summary) : ICommand<CallResult<ProposedSkillResponse>>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
        {
            var errors = new List<string>();
            if (!SkillFormatNames.All.Contains(instance.Format)) errors.Add("skill.format_unknown");
            if (string.IsNullOrWhiteSpace(instance.Content)) errors.Add("skill.content_required");
            else if (instance.Content.Length > SkillProposalLimits.MaxContentChars) errors.Add("skill.content_too_long");
            if (string.IsNullOrWhiteSpace(instance.Summary)) errors.Add("skill.summary_required");
            else if (instance.Summary.Length > SkillProposalLimits.MaxSummaryChars) errors.Add("skill.summary_too_long");
            return Task.FromResult(errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]));
        }
    }

    internal sealed class Handler(WorkQueue queue, TimeProvider clock, IOptions<WorkQueueOptions> options) : ICommandHandler<Command, CallResult<ProposedSkillResponse>>
    {
        public async Task<CallResult<ProposedSkillResponse>> Handle(Command command, CancellationToken cancellationToken)
        {
            var principal = command.Principal;
            // An agent proposes only for the skill it uses, and only while it answers a request: skill work itself cannot propose.
            if (SkillWorkKinds.Is(principal.Kind) || !string.Equals(principal.Agent, command.Skill, StringComparison.Ordinal))
                return CallResult<ProposedSkillResponse>.Failed(CallStatus.Forbidden);

            var input = new SkillWorkInput(
                SkillActions.Propose, command.Skill, null, null, command.Format, command.Content, command.Summary,
                SkillActorKinds.Agent, principal.Agent, AutoActivation: false);
            var settings = options.Value;
            var id = await queue.EnqueueAsync(
                new EnqueueRequest(
                    SkillWorkKinds.Proposal, command.Skill, SkillWorkPayload.Create(input), KeyFor(principal, command),
                    clock.GetUtcNow() + settings.SkillWorkDeadline, settings.SkillWorkMaxAttempts),
                cancellationToken);
            return CallResult<ProposedSkillResponse>.Ok(new ProposedSkillResponse(id.Value, AgentRequestStatuses.Queued));
        }

        /// <summary>The same text proposed again from the same claimed item is the same proposal.</summary>
        private static string KeyFor(AgentPrincipal principal, Command command) =>
            $"skill-proposal:{principal.ItemId:N}:{command.Skill}:{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(command.Format + "\n" + command.Content)))}";
    }
}
