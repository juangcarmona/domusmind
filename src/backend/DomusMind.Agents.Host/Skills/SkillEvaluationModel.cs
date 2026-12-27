namespace DomusMind.Agents.Host.Skills;

/// <summary>How far a change reaches (ADR-0022 decision 9). Only <see cref="Small"/> may ever be activated without a person.</summary>
internal enum ReachLevel { Small, Wide }

/// <summary>What the reach estimate looked at. Affected agents are the agents that load the skill.</summary>
internal sealed record ReachInput(string Skill, string ActiveFormat, string ProposedFormat, string ActiveContent, string ProposedContent, IReadOnlyList<string> AffectedAgents);

/// <summary>The estimate and the codes that explain it. A Small estimate has no reasons.</summary>
internal sealed record ReachEstimate(ReachLevel Level, IReadOnlyList<string> Reasons)
{
    public bool IsSmall => Level == ReachLevel.Small;
}

internal static class ReachReasons
{
    public const string NotTextOnly = "not_text_only";
    public const string ToolChange = "tool_change";
    public const string Reordered = "instruction_order_changed";
    public const string SeveralAgents = "several_agents";
    public const string NoAgent = "no_agent";
    public const string TopicPrefix = "topic:";
}

/// <summary>The result of one named case for the active and the proposed version. Failures are judge kinds, never model text.</summary>
internal sealed record CaseResult(string CaseId, bool ActivePassed, bool ProposedPassed, IReadOnlyList<string> ActiveFailures, IReadOnlyList<string> ProposedFailures);

/// <summary>A stored evaluation, bound to the exact digest of the proposed version and to the version that was active when it ran.</summary>
internal sealed record SkillEvaluationView(
    Guid Id, Guid VersionId, string Sha256, Guid ActiveVersionId, string ActiveSha256, string VerifierId, string VerifierVersion,
    ReachLevel Reach, IReadOnlyList<string> ReachReasons, bool AllPass, bool NoWorse, IReadOnlyList<CaseResult> Cases, DateTimeOffset At);

internal sealed record EvaluationOutcome(SkillEvaluationView? Evaluation, string? Refusal)
{
    public bool Stored => Evaluation is not null;
}

/// <summary>Reasons an evaluation is refused. They are codes; nothing is stored when one is returned.</summary>
internal static class EvaluationRefusals
{
    public const string UnknownVersion = "unknown_version";
    public const string DigestMismatch = "digest_mismatch";
    public const string NotEvaluable = "not_evaluable";
    public const string VerifierIsProposer = "verifier_is_proposer";
    public const string NoCases = "no_cases";
    public const string NoActiveVersion = "no_active_version";
}
