using Microsoft.Extensions.Options;

namespace DomusMind.Agents.Host.Skills;

/// <summary>
/// Reads the skill files shipped with the host (<c>skills/{agent}/v{n}.md</c>) once per start and stores the newest of each as
/// version 1 when the skill has no version. A file that differs from the stored version 1 is reported and never applied.
/// </summary>
internal sealed class SkillSeeder(SkillStore store, IOptions<AgentsHostOptions> options, ILogger<SkillSeeder> logger)
{
    public Task<SeedReport> SeedAsync(CancellationToken cancellationToken = default)
    {
        _ = (store, options, logger);
        throw new NotImplementedException();
    }
}
