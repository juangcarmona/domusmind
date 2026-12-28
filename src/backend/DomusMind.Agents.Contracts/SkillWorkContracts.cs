namespace DomusMind.Agents.Contracts;

// Shared wire records for governed skill changes (ADR-0022 decision 9, BR-SKILL-ACTIVATION). A proposal and a decision both reach
// the agents host as queued work; the host applies them to the skill store after it checks the exact version and digest again.

/// <summary>The kinds of work that carry a skill change. They are not agent requests: they have no member, no grant and no tools.</summary>
public static class SkillWorkKinds
{
    public const string Proposal = "skill_proposal";
    public const string Decision = "skill_decision";

    public static bool Is(string kind) => kind is Proposal or Decision;
}

/// <summary>What a skill work item asks the host to do. A person or an agent can propose or reject; only a person approves.</summary>
public static class SkillActions
{
    public const string Propose = "propose";
    public const string Approve = "approve";
    public const string Reject = "reject";
    public const string Rollback = "rollback";
    public const string PreviewRollback = "preview_rollback";
    public const string Check = "check";
}

/// <summary>Who or what made a change. A kind and an identifier, never a family member's name.</summary>
public static class SkillActorKinds
{
    public const string Agent = "agent";
    public const string Operator = "operator";
    public const string Manager = "manager";
    public const string Verifier = "verifier";
    public const string Product = "product";
}

/// <summary>The declared formats of a skill text. A skill is text for the model; it never carries a tool or a permission.</summary>
public static class SkillFormatNames
{
    public const string Markdown = "markdown";
    public const string Json = "json";
    public const string Yaml = "yaml";

    public static readonly string[] All = [Markdown, Json, Yaml];
}

/// <summary>Limits the core enforces on a proposal before it queues it. The host checks the content itself.</summary>
public static class SkillProposalLimits
{
    public const int MaxContentChars = 16_384;
    public const int MaxSummaryChars = 500;
}

/// <summary>
/// The body an agent sends to propose a version of a skill it uses. It carries no activation, state or approval field: a
/// proposal changes nothing until the verifier and the activation policy have decided.
/// </summary>
public sealed record ProposeSkillVersionRequest(string Format, string Content, string Summary);

/// <summary>The 202 body of a proposal: the work item that will store and verify it.</summary>
public sealed record ProposedSkillResponse(Guid Id, string Status);

/// <summary>
/// The input of a skill work item, as the host reads it. <paramref name="AutoActivation"/> is the operator's switch as the core
/// read it when the item was claimed; the host never reads it from anywhere else.
/// </summary>
public sealed record SkillWorkInput(
    string Action,
    string Skill,
    Guid? VersionId,
    string? Digest,
    string? Format,
    string? Content,
    string? Summary,
    string ActorKind,
    string ActorId,
    bool AutoActivation,
    Guid? ExpectedActiveVersionId = null);

/// <summary>Metadata for a rollback preview; no skill instructions are included.</summary>
public sealed record SkillRollbackPoint(Guid ActiveVersionId, Guid VersionId, int Number, string Digest);

/// <summary>Kinds of operator notice the host may write.</summary>
public static class OperatorNoticeKinds
{
    public const string SkillWaiting = "skill_waiting";
    public const string SkillAutoActivated = "skill_auto_activated";
    public const string SkillRolledBack = "skill_rolled_back";

    public const string SkillUnverified = "skill_unverified";
    public const string SkillPostCheckUnverified = "skill_post_check_unverified";
    public const string VerificationUnavailable = "verification_unavailable";

    public static readonly string[] All = [SkillWaiting, SkillAutoActivated, SkillRolledBack, SkillUnverified, SkillPostCheckUnverified];
}

/// <summary>
/// A notice for the operator about one skill version. It names the version and its digest and carries the verifier's reach
/// (<c>Small</c> or <c>Wide</c>) with its reason codes; it carries no skill text and no household data.
/// </summary>
public sealed record OperatorNoticeRequest(string Kind, Guid VersionId, string Digest, string Reach, IReadOnlyList<string> Reasons);

/// <summary>The current owner opt-in for a still-live proposal.</summary>
public sealed record SkillAutoActivationPermission(bool Allowed);

/// <summary>Deterministic case verdicts. No scenario input or model response crosses this boundary.</summary>
public sealed record SkillReviewCase(
    string Id, bool ActivePassed, bool ProposedPassed, IReadOnlyList<string> ActiveFailures, IReadOnlyList<string> ProposedFailures);

/// <summary>The verifier's review of the exact proposal revision, reported only on completion of the proposal work.</summary>
public sealed record SkillReviewEvidence(
    Guid VersionId, string Digest, string VerifierVersion, string ActiveDigest, string Reach, IReadOnlyList<string> Reasons,
    bool AllPass, bool NoWorse, IReadOnlyList<SkillReviewCase> Cases);

/// <summary>Outcome words of a skill work item, completed as the answer. The host reports the outcome; the core never reads them as authority.</summary>
public static class SkillWorkOutcomes
{
    public const string Applied = "applied";
    public const string Waiting = "waiting";
    public const string Activated = "activated";
    public const string Rejected = "rejected";
    public const string Unverified = "unverified";
    public const string Checked = "checked";
    public const string RolledBack = "rolled_back";
    public const string RollbackPreview = "rollback_preview";
    public const string RefusedPrefix = "refused:";
}
