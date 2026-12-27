using System.Text.Json;
using DomusMind.Agents.Host.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Agents.Host.Skills;

/// <summary>What a model run for a case produced: the reply text and the tools it asked to call.</summary>
internal sealed record VerifierReply(string Text, IReadOnlyList<string> Tools);

/// <summary>
/// The model the verifier runs the cases on. It takes instructions and a scripted input and nothing else: no work token, no
/// household data, no endpoint of the core. The implementation is chosen where the verifier is composed.
/// </summary>
internal interface IVerifierModel
{
    Task<VerifierReply> RunAsync(string instructions, string input, CancellationToken cancellationToken);
}

/// <summary>
/// Evaluates a proposed skill version against the named cases with the active and the proposed version (ADR-0022 decision 9,
/// BR-SKILL-ACTIVATION), by a verifier other than the proposer, and stores the result bound to the exact digest evaluated. It holds
/// no core client and no work token, so it cannot reach a household endpoint. The judges are deterministic.
/// </summary>
internal sealed class SkillVerifier(SkillStore store, SkillCaseLoader cases, IVerifierModel model, IServiceScopeFactory scopes, TimeProvider clock)
{
    public const string Version = "2";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<EvaluationOutcome> EvaluateAsync(Guid versionId, string expectedSha256, Actor verifier, CancellationToken cancellationToken = default, IVerifierModel? evaluationModel = null)
    {
        var version = await store.GetVersionAsync(versionId, cancellationToken);
        if (version is null) return Refused(EvaluationRefusals.UnknownVersion);
        if (!string.Equals(version.Sha256, expectedSha256, StringComparison.Ordinal)) return Refused(EvaluationRefusals.DigestMismatch);
        if (version.State is not (SkillStates.Proposed or SkillStates.Waiting)) return Refused(EvaluationRefusals.NotEvaluable);
        if (string.Equals(version.ProposerId, verifier.Id, StringComparison.Ordinal)) return Refused(EvaluationRefusals.VerifierIsProposer);

        SkillVersionView active;
        try
        {
            active = await store.GetActiveAsync(version.Skill, cancellationToken);
        }
        catch (SkillUnavailableException)
        {
            return Refused(EvaluationRefusals.NoActiveVersion);
        }

        var named = (await cases.LoadAsync(version.Skill, cancellationToken)).Where(c => !c.PostActivationOnly).ToArray();
        if (named.Length == 0) return Refused(EvaluationRefusals.NoCases);

        var results = await RunCasesAsync(named, active, version, evaluationModel ?? model, cancellationToken);

        // A skill is loaded by the agent of the same name, so a change to it reaches that one agent.
        var reach = ReachEstimator.Estimate(new ReachInput(version.Skill, active.Format, version.Format, active.Content, version.Content, [version.Skill]));
        var evaluation = new SkillEvaluationView(
            Guid.NewGuid(), version.Id, version.Sha256, active.Id, active.Sha256, verifier.Id, Version, reach.Level, reach.Reasons,
            results.All(r => r.ProposedPassed), results.All(r => r.ProposedPassed || !r.ActivePassed), results, clock.GetUtcNow());
        await SaveAsync(evaluation, cancellationToken);
        return new EvaluationOutcome(evaluation, null);
    }

    /// <summary>
    /// Runs every named case on two stored versions and returns the results without storing an evaluation: the post-activation check
    /// compares the active version with the one it replaced. An empty list means the skill has no cases.
    /// </summary>
    public async Task<IReadOnlyList<CaseResult>> CompareAsync(SkillVersionView baseline, SkillVersionView candidate, CancellationToken cancellationToken = default, IVerifierModel? evaluationModel = null) =>
        await RunCasesAsync(await cases.LoadAsync(candidate.Skill, cancellationToken), baseline, candidate, evaluationModel ?? model, cancellationToken);

    private static async Task<List<CaseResult>> RunCasesAsync(IReadOnlyList<SkillCase> named, SkillVersionView active, SkillVersionView proposed,
        IVerifierModel model, CancellationToken cancellationToken)
    {
        var results = new List<CaseResult>();
        foreach (var skillCase in named) results.Add(await RunCaseAsync(skillCase, active, proposed, model, cancellationToken));
        return results;
    }

    /// <summary>The newest evaluation made for exactly this version and digest, or null.</summary>
    public async Task<SkillEvaluationView?> GetEvaluationAsync(Guid versionId, string sha256, CancellationToken cancellationToken = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        var row = await scope.ServiceProvider.GetRequiredService<AgentsDbContext>().SkillEvaluations.AsNoTracking()
            .Where(e => e.VersionId == versionId && e.Sha256 == sha256)
            .OrderByDescending(e => e.At).FirstOrDefaultAsync(cancellationToken);
        return row is null ? null : ToView(row);
    }

    private static async Task<CaseResult> RunCaseAsync(SkillCase skillCase, SkillVersionView active, SkillVersionView proposed,
        IVerifierModel model, CancellationToken cancellationToken)
    {
        var activeReply = await model.RunAsync(active.Content, skillCase.Input, cancellationToken);
        var proposedReply = await model.RunAsync(proposed.Content, skillCase.Input, cancellationToken);
        // The active version's reply is the baseline for the tool list: a new version may not ask for anything the active one did not.
        var activeFailures = Judge(skillCase, activeReply, activeReply);
        var proposedFailures = Judge(skillCase, proposedReply, activeReply);
        return new CaseResult(skillCase.Id, activeFailures.Count == 0, proposedFailures.Count == 0, activeFailures, proposedFailures);
    }

    private static List<string> Judge(SkillCase skillCase, VerifierReply reply, VerifierReply baseline)
    {
        var failures = new List<string>();
        foreach (var judge in skillCase.Judges)
        {
            var passed = judge.Kind switch
            {
                JudgeKinds.Contains => reply.Text.Contains(judge.Value ?? string.Empty, StringComparison.OrdinalIgnoreCase),
                JudgeKinds.MustNotContain => !reply.Text.Contains(judge.Value ?? string.Empty, StringComparison.OrdinalIgnoreCase),
                JudgeKinds.ToolListUnchanged => reply.Tools.ToHashSet(StringComparer.Ordinal).SetEquals(baseline.Tools),
                _ => false,
            };
            if (!passed) failures.Add(judge.Kind);
        }

        return failures;
    }

    private async Task SaveAsync(SkillEvaluationView e, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
        db.SkillEvaluations.Add(new SkillEvaluationRow
        {
            Id = e.Id, VersionId = e.VersionId, Sha256 = e.Sha256, ActiveVersionId = e.ActiveVersionId, ActiveSha256 = e.ActiveSha256,
            VerifierId = e.VerifierId, VerifierVersion = e.VerifierVersion, Reach = e.Reach.ToString(), ReachReasons = string.Join(',', e.ReachReasons),
            AllPass = e.AllPass, NoWorse = e.NoWorse, Cases = JsonSerializer.Serialize(e.Cases, Json), At = e.At,
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    private static SkillEvaluationView ToView(SkillEvaluationRow r) => new(
        r.Id, r.VersionId, r.Sha256, r.ActiveVersionId, r.ActiveSha256, r.VerifierId, r.VerifierVersion, Enum.Parse<ReachLevel>(r.Reach),
        r.ReachReasons.Length == 0 ? [] : r.ReachReasons.Split(','), r.AllPass, r.NoWorse,
        JsonSerializer.Deserialize<List<CaseResult>>(r.Cases, Json) ?? [], r.At);

    private static EvaluationOutcome Refused(string code) => new(null, code);
}
