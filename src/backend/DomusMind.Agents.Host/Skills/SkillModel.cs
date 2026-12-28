using DomusMind.Agents.Contracts;

namespace DomusMind.Agents.Host.Skills;

/// <summary>Lifecycle states of a stored skill version (ADR-0022 decision 9). The state is the only column that changes after the row is written.</summary>
internal static class SkillStates
{
    public const string Proposed = "PROPOSED";
    public const string Waiting = "WAITING";
    public const string Active = "ACTIVE";
    public const string Retired = "RETIRED";
    public const string Rejected = "REJECTED";

    public static readonly string[] All = [Proposed, Waiting, Active, Retired, Rejected];
}

/// <summary>The declared format of a skill text. A skill is text for the model; it never carries a tool or a permission.</summary>
internal static class SkillFormats
{
    public const string Markdown = SkillFormatNames.Markdown;
    public const string Json = SkillFormatNames.Json;
    public const string Yaml = SkillFormatNames.Yaml;

    public static readonly string[] All = SkillFormatNames.All;
}

/// <summary>Reasons a text is refused before it is stored. They are codes, never the refused text.</summary>
internal static class SkillRefusals
{
    public const string InvalidName = "invalid_name";
    public const string UnknownSkill = "unknown_skill";
    public const string UnknownFormat = "unknown_format";
    public const string Empty = "empty";
    public const string TooLarge = "too_large";
    public const string Binary = "binary";
    public const string InvalidJson = "invalid_json";
    public const string InvalidYaml = "invalid_yaml";
    public const string InvalidFrontMatter = "invalid_front_matter";
}

/// <summary>Who or what made a change: a kind (repository, agent, operator, manager, verifier, product) and an identifier. Never a family member's name.</summary>
internal sealed record Actor(string Kind, string Id)
{
    public static readonly Actor Repository = new("repository", "seed");
}

internal sealed record SkillVersionView(
    Guid Id, string Skill, int Number, string Format, string Content, string Sha256, string State,
    string ProposerKind, string ProposerId, string Summary);

internal sealed record ProposalOutcome(SkillVersionView? Version, string? Refusal)
{
    public bool Stored => Version is not null;
}

internal enum SeedOutcome { Seeded, Unchanged, Differs, Refused }

internal sealed record SeedResult(SeedOutcome Outcome, string? Reason = null);

internal sealed record SeedConflict(string Skill, string Reason);

internal sealed record SeedReport(IReadOnlyList<string> Seeded, IReadOnlyList<string> Unchanged, IReadOnlyList<SeedConflict> NotApplied);

/// <summary>The skill the runner asked for has no active version, so the run is refused rather than started with empty instructions.</summary>
internal sealed class SkillUnavailableException(string skill) : InvalidOperationException($"No active version of skill '{skill}'.");

/// <summary>A lifecycle move that the guard refused, with a code the caller can act on.</summary>
internal sealed class SkillTransitionException(string code, string message) : InvalidOperationException(message)
{
    public string Code { get; } = code;
}

internal static class SkillTransitionCodes
{
    public const string UnknownVersion = "unknown_version";
    public const string DigestMismatch = "digest_mismatch";
    public const string IllegalMove = "illegal_move";
    public const string Stale = "stale";
}

internal static class SkillLimits
{
    public const int MaxContentChars = SkillProposalLimits.MaxContentChars;
    public const int MaxSummaryChars = SkillProposalLimits.MaxSummaryChars;
}
