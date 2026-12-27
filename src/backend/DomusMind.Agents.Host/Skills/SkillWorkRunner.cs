using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Core;
using DomusMind.Agents.Host.Running;

namespace DomusMind.Agents.Host.Skills;

/// <summary>
/// Runs one claimed skill work item: reads its input, applies it through <see cref="SkillWork"/> and completes with the outcome word.
/// It never calls a model for the household and never logs the input, which holds skill text.
/// </summary>
internal sealed class SkillWorkRunner(SkillWork work, CoreClient core, CoreVerifierModelFactory? modelFactory = null)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<RunOutcome> RunAsync(ClaimWorkResponse claim, CancellationToken cancellationToken)
    {
        try
        {
            var input = JsonSerializer.Deserialize<SkillWorkInput>(claim.Item.Input, Json);
            if (input is null) return new RunOutcome.Failed(AgentOutcomeCodes.AgentsUnavailable, Retryable: false);
            if (claim.Item.Kind == SkillWorkKinds.Decision && input.Action == SkillActions.PreviewRollback)
                return new RunOutcome.Completed(SkillWorkOutcomes.RollbackPreview, 0, 0,
                    SkillRollback: await work.PreviewRollbackAsync(input, cancellationToken));
            using var model = modelFactory?.Create(claim);
            SkillReviewEvidence? review = null;
            var outcome = await work.HandleAsync(claim.Item.Kind, input, claim.WorkToken, claim.Item.Id, cancellationToken, model,
                recordReview: evidence => review = evidence,
                canAutoActivate: ct => core.IsSkillAutoActivationAllowedAsync(claim.WorkToken, claim.Item.Id, ct));
            return new RunOutcome.Completed(outcome, 0, 0, review);
        }
        catch (JsonException)
        {
            return new RunOutcome.Failed(AgentOutcomeCodes.AgentsUnavailable, Retryable: false);
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            // The core or the agents database was not reachable: the work is tried again while attempts remain.
            return new RunOutcome.Failed(AgentOutcomeCodes.AgentsUnavailable, Retryable: true);
        }
    }
}

/// <summary>The verifier model of a host with none configured. Every evaluation fails, so a proposal stays unverified and nothing activates.</summary>
internal sealed class UnavailableVerifierModel : IVerifierModel
{
    public Task<VerifierReply> RunAsync(string instructions, string input, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("No verifier model is configured.");
}
