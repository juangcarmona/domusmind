namespace DomusMind.Modules.Platform.Persistence;

/// <summary>
/// One row of platform.operator_notices: something the operator should know about a skill version, written by the agents host and
/// read by the operator. It names the version and its digest and holds reach codes, never skill text or household data. The core
/// derives the audience (who may decide) itself, so the host cannot widen it.
/// </summary>
internal sealed class OperatorNotice
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Skill { get; set; } = string.Empty;
    public Guid VersionId { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Reach { get; set; } = string.Empty;
    public string Reasons { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>One row of platform.settings: a named switch only the operator endpoints write.</summary>
internal sealed class PlatformSetting
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}
