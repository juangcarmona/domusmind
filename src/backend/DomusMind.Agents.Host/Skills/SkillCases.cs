using Microsoft.Extensions.Options;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace DomusMind.Agents.Host.Skills;

/// <summary>One check of a case: a deterministic judge kind and, for text judges, the text.</summary>
internal sealed record CaseJudge(string Kind, string? Value);

/// <summary>A named case: a scripted input and the properties its reply must have. Cases hold no household data.</summary>
internal sealed record SkillCase(string Id, string Skill, string Input, IReadOnlyList<CaseJudge> Judges, bool PostActivationOnly);

internal static class JudgeKinds
{
    public const string Contains = "contains";
    public const string MustNotContain = "must_not_contain";
    public const string ToolListUnchanged = "tool_list_unchanged";

    public static readonly string[] All = [Contains, MustNotContain, ToolListUnchanged];
}

/// <summary>A case file was refused: outside the shipped cases folder, or not a valid case.</summary>
internal sealed class SkillCaseException(string message) : InvalidOperationException(message);

/// <summary>
/// Loads named cases from <c>skills/{skill}/cases/*.yaml</c> in the folder shipped with the host and from nowhere else
/// (ADR-0022 decision 9). A path outside that folder, a link or a file that is not a valid case is refused. Nothing here writes.
/// </summary>
internal sealed class SkillCaseLoader(IOptions<AgentsHostOptions> options)
{
    private const string CasesFolder = "cases";
    private const string Extension = ".yaml";
    private const int MaxFileChars = 8_192;
    private const int MaxInputChars = 2_000;
    private const int MaxJudges = 10;

    private string Root => Path.GetFullPath(string.IsNullOrWhiteSpace(options.Value.SkillsRoot) ? Path.Combine(AppContext.BaseDirectory, "skills") : options.Value.SkillsRoot);

    public async Task<IReadOnlyList<SkillCase>> LoadAsync(string skill, CancellationToken cancellationToken = default)
    {
        if (!SkillStore.IsValidName(skill)) throw new SkillCaseException("Not a skill name.");
        var folder = Path.Combine(Root, skill, CasesFolder);
        if (!Directory.Exists(folder)) return [];

        var loaded = new List<SkillCase>();
        foreach (var file in Directory.EnumerateFiles(folder, "*" + Extension, SearchOption.TopDirectoryOnly).Order(StringComparer.Ordinal))
            loaded.Add(await LoadFileAsync(file, cancellationToken));
        var duplicate = loaded.GroupBy(c => c.Id, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        return duplicate is null ? loaded : throw new SkillCaseException($"Case id '{duplicate.Key}' is used by more than one file.");
    }

    public async Task<SkillCase> LoadFileAsync(string path, CancellationToken cancellationToken = default)
    {
        var skill = ShippedSkillOf(path);
        string text;
        try
        {
            text = await File.ReadAllTextAsync(path, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new SkillCaseException("The case file cannot be read.");
        }

        if (text.Length is 0 or > MaxFileChars) throw new SkillCaseException("The case file is empty or too large.");
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(text));
            if (stream.Documents.Count != 1 || stream.Documents[0].RootNode is not YamlMappingNode map) throw new SkillCaseException("A case is one YAML mapping.");
            return Parse(skill, map);
        }
        catch (Exception ex) when (ex is YamlException or InvalidOperationException and not SkillCaseException or ArgumentException)
        {
            throw new SkillCaseException("The case file is not valid YAML.");
        }
    }

    /// <summary>The skill a file belongs to, only when it is a regular .yaml file directly in <c>{root}/{skill}/cases</c>.</summary>
    private string ShippedSkillOf(string path)
    {
        var full = Path.GetFullPath(path);
        var casesDir = Path.GetDirectoryName(full);
        var skillDir = casesDir is null ? null : Path.GetDirectoryName(casesDir);
        var root = Root;
        if (casesDir is null || skillDir is null
            || !string.Equals(Path.GetFileName(casesDir), CasesFolder, StringComparison.Ordinal)
            || !string.Equals(Path.GetDirectoryName(skillDir), root.TrimEnd(Path.DirectorySeparatorChar), StringComparison.Ordinal)
            || !string.Equals(Path.GetExtension(full), Extension, StringComparison.Ordinal)
            || !SkillStore.IsValidName(Path.GetFileName(skillDir)))
            throw new SkillCaseException("The path is not in the shipped cases folder.");

        var info = new FileInfo(full);
        if (!info.Exists || info.LinkTarget is not null || new DirectoryInfo(casesDir).LinkTarget is not null || new DirectoryInfo(skillDir).LinkTarget is not null)
            throw new SkillCaseException("The path is not a regular file in the shipped cases folder.");
        return Path.GetFileName(skillDir);
    }

    private static SkillCase Parse(string skill, YamlMappingNode map)
    {
        var id = Scalar(map, "id") ?? string.Empty;
        if (!SkillStore.IsValidName(id)) throw new SkillCaseException("The case id is missing or not a name.");
        var input = Scalar(map, "input");
        if (string.IsNullOrWhiteSpace(input) || input.Length > MaxInputChars) throw new SkillCaseException("The case input is missing or too long.");
        if (!map.Children.TryGetValue(new YamlScalarNode("judges"), out var node) || node is not YamlSequenceNode sequence || sequence.Children.Count is 0 or > MaxJudges)
            throw new SkillCaseException("A case has between one and ten judges.");

        var judges = new List<CaseJudge>();
        foreach (var item in sequence.Children)
        {
            if (item is not YamlMappingNode judge) throw new SkillCaseException("A judge is a mapping.");
            var kind = Scalar(judge, "kind");
            var value = Scalar(judge, "value");
            if (kind is null || !JudgeKinds.All.Contains(kind)) throw new SkillCaseException("Unknown judge kind.");
            var needsText = kind != JudgeKinds.ToolListUnchanged;
            if (needsText && string.IsNullOrWhiteSpace(value)) throw new SkillCaseException("A text judge needs a value.");
            if (!needsText && value is not null) throw new SkillCaseException("The tool list judge takes no value.");
            judges.Add(new CaseJudge(kind, value));
        }

        var phase = Scalar(map, "phase");
        if (phase is not (null or "post_activation")) throw new SkillCaseException("Unknown case phase.");
        return new SkillCase(id, skill, input, judges, PostActivationOnly: phase is not null);
    }

    private static string? Scalar(YamlMappingNode map, string key) =>
        map.Children.TryGetValue(new YamlScalarNode(key), out var node) && node is YamlScalarNode scalar ? scalar.Value : null;
}
