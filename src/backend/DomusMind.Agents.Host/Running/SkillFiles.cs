namespace DomusMind.Agents.Host.Running;

/// <summary>
/// The first skill version is a file shipped with the host: <c>skills/{agent}/v1.md</c> (ADR-0022 decision 9; there is no
/// skill store yet). An agent without a file is refused rather than run with empty instructions.
/// </summary>
internal sealed class SkillFiles
{
    public const string Version = "v1";

    private readonly string root;

    public SkillFiles(Microsoft.Extensions.Options.IOptions<AgentsHostOptions> options) =>
        root = string.IsNullOrWhiteSpace(options.Value.SkillsRoot) ? Path.Combine(AppContext.BaseDirectory, "skills") : options.Value.SkillsRoot;

    public string Read(string agent)
    {
        if (agent.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            throw new InvalidOperationException("The agent name is not a valid skill folder name.");
        var path = Path.Combine(root, agent, Version + ".md");
        return File.Exists(path) ? File.ReadAllText(path) : throw new FileNotFoundException("No skill file for this agent.", path);
    }
}
