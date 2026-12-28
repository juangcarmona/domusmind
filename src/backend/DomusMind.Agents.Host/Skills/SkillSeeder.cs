using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace DomusMind.Agents.Host.Skills;

/// <summary>
/// Reads the skill files shipped with the host (<c>skills/{agent}/v{n}.md</c>) once per start and stores the newest of each as
/// version 1 when the skill has no version. A file that differs from the stored version 1 is reported and never applied.
/// This is the only place the host reads skill text from a file.
/// </summary>
internal sealed partial class SkillSeeder(SkillStore store, IOptions<AgentsHostOptions> options, ILogger<SkillSeeder> logger)
{
    [GeneratedRegex(@"^v(?<n>\d{1,6})\.md$", RegexOptions.CultureInvariant)]
    private static partial Regex VersionFile();

    public async Task<SeedReport> SeedAsync(CancellationToken cancellationToken = default)
    {
        var root = string.IsNullOrWhiteSpace(options.Value.SkillsRoot) ? Path.Combine(AppContext.BaseDirectory, "skills") : options.Value.SkillsRoot;
        var seeded = new List<string>();
        var unchanged = new List<string>();
        var notApplied = new List<SeedConflict>();
        if (!Directory.Exists(root))
        {
            logger.LogWarning("The skills folder does not exist; no skill was seeded.");
            return new SeedReport(seeded, unchanged, notApplied);
        }

        foreach (var folder in Directory.EnumerateDirectories(root).Order(StringComparer.Ordinal))
        {
            var skill = Path.GetFileName(folder);
            var newest = Directory.EnumerateFiles(folder)
                .Select(path => (Path: path, Match: VersionFile().Match(Path.GetFileName(path))))
                .Where(f => f.Match.Success)
                .OrderByDescending(f => int.Parse(f.Match.Groups["n"].Value, System.Globalization.CultureInfo.InvariantCulture))
                .Select(f => f.Path)
                .FirstOrDefault();
            if (newest is null) continue;

            var result = await store.SeedOneAsync(skill, SkillFormats.Markdown, await File.ReadAllTextAsync(newest, cancellationToken), cancellationToken);
            switch (result.Outcome)
            {
                case SeedOutcome.Seeded:
                    seeded.Add(skill);
                    logger.LogInformation("Seeded skill {Skill} from the repository file.", skill);
                    break;
                case SeedOutcome.Unchanged:
                    unchanged.Add(skill);
                    break;
                default:
                    notApplied.Add(new SeedConflict(skill, result.Reason ?? result.Outcome.ToString()));
                    logger.LogWarning("The repository file of skill {Skill} was not applied: {Reason}.", skill, result.Reason);
                    break;
            }
        }

        return new SeedReport(seeded, unchanged, notApplied);
    }
}
