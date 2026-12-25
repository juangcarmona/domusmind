namespace DomusMind.Agents.Host.Skills;

/// <summary>The skill store in the agents database: immutable versions, one active version per skill, a history of every move.</summary>
internal sealed class SkillStore(IServiceScopeFactory scopes, TimeProvider clock)
{
    public Task<SkillVersionView> GetActiveAsync(string skill, CancellationToken cancellationToken = default)
    {
        _ = (scopes, clock);
        throw new NotImplementedException();
    }

    public Task<ProposalOutcome> ProposeAsync(string skill, string format, string content, string summary, Actor proposer, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public Task<SkillVersionView> TransitionAsync(Guid versionId, string expectedSha256, string to, Actor actor, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    /// <summary>Stores the first version of a skill from a repository file, once. A skill that already has a version is never changed here.</summary>
    public Task<SeedOutcome> SeedOneAsync(string skill, string format, string content, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
