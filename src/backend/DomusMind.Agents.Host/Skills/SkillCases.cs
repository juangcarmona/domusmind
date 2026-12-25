using Microsoft.Extensions.Options;

namespace DomusMind.Agents.Host.Skills;

/// <summary>One check of a case: a deterministic judge kind and, for text judges, the text.</summary>
internal sealed record CaseJudge(string Kind, string? Value);

/// <summary>A named case: a scripted input and the properties its reply must have. Cases hold no household data.</summary>
internal sealed record SkillCase(string Id, string Skill, string Input, IReadOnlyList<CaseJudge> Judges);

internal static class JudgeKinds
{
    public const string Contains = "contains";
    public const string MustNotContain = "must_not_contain";
    public const string ToolListUnchanged = "tool_list_unchanged";

    public static readonly string[] All = [Contains, MustNotContain, ToolListUnchanged];
}

/// <summary>A case file was refused: outside the shipped cases folder, or not a valid case.</summary>
internal sealed class SkillCaseException(string message) : InvalidOperationException(message);

/// <summary>Loads named cases from the cases folder shipped with the host and from nowhere else.</summary>
internal sealed class SkillCaseLoader(IOptions<AgentsHostOptions> options)
{
    public Task<IReadOnlyList<SkillCase>> LoadAsync(string skill, CancellationToken cancellationToken = default)
    {
        _ = options;
        throw new NotImplementedException();
    }

    public Task<SkillCase> LoadFileAsync(string path, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
