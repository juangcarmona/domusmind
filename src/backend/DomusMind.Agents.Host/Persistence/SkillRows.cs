namespace DomusMind.Agents.Host.Persistence;

/// <summary>A skill: a name and a pointer to its active version (ADR-0022 decision 9).</summary>
internal sealed class SkillRow
{
    public string Name { get; set; } = string.Empty;
    public Guid? ActiveVersionId { get; set; }
}

/// <summary>
/// One stored version of a skill. Every column except <see cref="State"/> is fixed when the row is written; the database
/// trigger refuses a change of content, digest or provenance and any delete. The digest is computed by the store.
/// </summary>
internal sealed class SkillVersionRow
{
    public Guid Id { get; set; }
    public string Skill { get; set; } = string.Empty;
    public int Number { get; set; }
    public string Format { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Sha256 { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string ProposerKind { get; set; } = string.Empty;
    public string ProposerId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public string State { get; set; } = string.Empty;
}

/// <summary>One move of a version through its lifecycle: who, when, the digest it applied to. Insert-only.</summary>
internal sealed class SkillEventRow
{
    public Guid Id { get; set; }
    public Guid VersionId { get; set; }
    public string? FromState { get; set; }
    public string ToState { get; set; } = string.Empty;
    public string ActorKind { get; set; } = string.Empty;
    public string ActorId { get; set; } = string.Empty;
    public DateTimeOffset At { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public Guid? ResultId { get; set; }
}

/// <summary>
/// The verifier's result for one proposed version, bound to the digest it evaluated and to the active version it compared with.
/// Insert-only: the database refuses a change, a delete and a digest that is not the version's.
/// </summary>
internal sealed class SkillEvaluationRow
{
    public Guid Id { get; set; }
    public Guid VersionId { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public Guid ActiveVersionId { get; set; }
    public string ActiveSha256 { get; set; } = string.Empty;
    public string VerifierId { get; set; } = string.Empty;
    public string VerifierVersion { get; set; } = string.Empty;
    public string Reach { get; set; } = string.Empty;
    public string ReachReasons { get; set; } = string.Empty;
    public bool AllPass { get; set; }
    public bool NoWorse { get; set; }
    public string Cases { get; set; } = string.Empty;
    public DateTimeOffset At { get; set; }
}
