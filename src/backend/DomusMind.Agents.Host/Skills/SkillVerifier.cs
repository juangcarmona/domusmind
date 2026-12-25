namespace DomusMind.Agents.Host.Skills;

/// <summary>What a model run for a case produced: the reply text and the tools it asked to call.</summary>
internal sealed record VerifierReply(string Text, IReadOnlyList<string> Tools);

/// <summary>The model the verifier runs the cases on. It takes instructions and a scripted input and nothing else: no token, no household data.</summary>
internal interface IVerifierModel
{
    Task<VerifierReply> RunAsync(string instructions, string input, CancellationToken cancellationToken);
}

/// <summary>Evaluates a proposed skill version against the named cases, apart from every household endpoint.</summary>
internal sealed class SkillVerifier(SkillStore store, SkillCaseLoader cases, IVerifierModel model, IServiceScopeFactory scopes, TimeProvider clock)
{
    public const string Version = "1";

    public Task<EvaluationOutcome> EvaluateAsync(Guid versionId, string expectedSha256, Actor verifier, CancellationToken cancellationToken = default)
    {
        _ = (store, cases, model, scopes, clock);
        throw new NotImplementedException();
    }

    public Task<SkillEvaluationView?> GetEvaluationAsync(Guid versionId, string sha256, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
