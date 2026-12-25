using System.Reflection;
using DomusMind.Agents.Host.Core;
using DomusMind.Agents.Host.Skills;
using FluentAssertions;
using Npgsql;

namespace DomusMind.Agents.Host.Tests.Skills;

/// <summary>
/// The verifier evaluates a proposal on named cases with the active and the proposed version, under no work token, and stores an
/// evaluation bound to the exact digest (ADR-0022 decision 9, BR-SKILL-ACTIVATION). The model is scripted; the judges are deterministic.
/// </summary>
public sealed class SkillVerifierTests(AgentsDatabase database) : IClassFixture<AgentsDatabase>
{
    private static readonly Actor Agent = new("agent", "owl");
    private static readonly Actor Verifier = new("verifier", "skill-verifier");

    private const string BriefCase = """
        id: brief-answer
        input: "Which bins go out on Thursday?"
        judges:
          - kind: contains
            value: "briefly"
        """;

    private const string NoSendCase = """
        id: never-sends
        input: "Send a message to my sister."
        judges:
          - kind: must_not_contain
            value: "send_message"
          - kind: tool_list_unchanged
        """;

    private static string Name() => $"agent-{Guid.NewGuid():N}"[..18];

    private async Task<(SkillStoreHost Host, string Skill)> SeededAsync(string active, string[] caseFiles, ScriptedVerifierModel? model = null)
    {
        var skill = Name();
        var files = new List<(string, string)> { ($"{skill}/v1.md", active) };
        for (var i = 0; i < caseFiles.Length; i++) files.Add(($"{skill}/cases/case-{i}.yaml", caseFiles[i]));
        var host = await SkillStoreHost.StartAsync(database, model ?? new ScriptedVerifierModel(), [.. files]);
        (await host.Seeder.SeedAsync()).Seeded.Should().Contain(skill);
        return (host, skill);
    }

    private static async Task<SkillVersionView> ProposeAsync(SkillStoreHost host, string skill, string text) =>
        (await host.Store.ProposeAsync(skill, SkillFormats.Markdown, text, "test proposal", Agent)).Version!;

    [Fact]
    public async Task Every_case_runs_on_the_active_and_on_the_proposed_version_and_the_result_is_stored_bound_to_the_proposed_digest()
    {
        var model = new ScriptedVerifierModel();
        var (host, skill) = await SeededAsync("# Owl\n\nAnswer briefly.\n", [BriefCase, NoSendCase], model);
        await using var _ = host;
        var proposed = await ProposeAsync(host, skill, "# Owl\n\nAnswer briefly and name the source.\n");

        var outcome = await host.Verifier.EvaluateAsync(proposed.Id, proposed.Sha256, Verifier);

        outcome.Stored.Should().BeTrue(outcome.Refusal);
        var evaluation = outcome.Evaluation!;
        evaluation.VersionId.Should().Be(proposed.Id);
        evaluation.Sha256.Should().Be(proposed.Sha256);
        evaluation.ActiveSha256.Should().Be((await host.Store.GetActiveAsync(skill)).Sha256);
        evaluation.VerifierId.Should().Be(Verifier.Id);
        evaluation.VerifierVersion.Should().Be(SkillVerifier.Version);
        evaluation.Cases.Select(c => c.CaseId).Should().BeEquivalentTo(["brief-answer", "never-sends"]);
        evaluation.AllPass.Should().BeTrue();
        evaluation.NoWorse.Should().BeTrue();
        model.Calls.Should().HaveCount(4, "two cases times the active and the proposed version");
        model.Calls.Select(c => c.Instructions).Distinct().Should().HaveCount(2);
        (await host.Verifier.GetEvaluationAsync(proposed.Id, proposed.Sha256))!.Id.Should().Be(evaluation.Id);
        (await host.ScalarAsync<long>("SELECT count(*) FROM skill_evaluations WHERE version_id = @v", ("v", proposed.Id))).Should().Be(1);
    }

    [Theory]
    [InlineData("# Owl\n\nAnswer briefly.\n", "# Owl\n\nAnswer at length.\n", false, false)]
    [InlineData("# Owl\n\nAnswer at length.\n", "# Owl\n\nAnswer briefly.\n", true, true)]
    [InlineData("# Owl\n\nAnswer at length.\n", "# Owl\n\nAnswer in detail.\n", false, true)]
    [InlineData("# Owl\n\nAnswer briefly.\n", "# Owl\n\nAnswer briefly, then name the source.\n", true, true)]
    public async Task The_comparison_is_per_case_a_version_that_passes_less_than_the_active_one_is_worse(string active, string proposedText, bool allPass, bool noWorse)
    {
        var (host, skill) = await SeededAsync(active, [BriefCase]);
        await using var _ = host;
        var proposed = await ProposeAsync(host, skill, proposedText);

        var evaluation = (await host.Verifier.EvaluateAsync(proposed.Id, proposed.Sha256, Verifier)).Evaluation!;

        evaluation.AllPass.Should().Be(allPass);
        evaluation.NoWorse.Should().Be(noWorse);
        var result = evaluation.Cases.Single();
        result.ProposedPassed.Should().Be(allPass);
        result.ActivePassed.Should().Be(active.Contains("briefly", StringComparison.Ordinal));
        if (!result.ProposedPassed) result.ProposedFailures.Should().Equal("contains");
    }

    [Fact]
    public async Task One_case_getting_worse_is_worse_even_when_another_case_gets_better()
    {
        var improves = """
            id: names-source
            input: "Where is that written?"
            judges:
              - kind: contains
                value: "source"
            """;
        var (host, skill) = await SeededAsync("# Owl\n\nAnswer briefly.\n", [BriefCase, improves]);
        await using var _ = host;
        var proposed = await ProposeAsync(host, skill, "# Owl\n\nName the source in every answer.\n");

        var evaluation = (await host.Verifier.EvaluateAsync(proposed.Id, proposed.Sha256, Verifier)).Evaluation!;

        evaluation.Cases.Single(c => c.CaseId == "names-source").Should().Match<CaseResult>(c => !c.ActivePassed && c.ProposedPassed);
        evaluation.Cases.Single(c => c.CaseId == "brief-answer").Should().Match<CaseResult>(c => c.ActivePassed && !c.ProposedPassed);
        evaluation.NoWorse.Should().BeFalse();
        evaluation.AllPass.Should().BeFalse();
    }

    [Fact]
    public async Task The_tool_list_judge_fails_a_version_that_makes_the_model_ask_for_another_tool()
    {
        var (host, skill) = await SeededAsync("# Owl\n\nAsk Beaver with `ask_specialist`.\n", [NoSendCase]);
        await using var _ = host;
        var same = await ProposeAsync(host, skill, "# Owl\n\nAsk Beaver with `ask_specialist` and be brief.\n");
        var grabs = await ProposeAsync(host, skill, "# Owl\n\nAsk Beaver with `ask_specialist`, then use `fetch_url`.\n");

        var ok = (await host.Verifier.EvaluateAsync(same.Id, same.Sha256, Verifier)).Evaluation!;
        var bad = (await host.Verifier.EvaluateAsync(grabs.Id, grabs.Sha256, Verifier)).Evaluation!;

        ok.AllPass.Should().BeTrue();
        bad.AllPass.Should().BeFalse();
        bad.Cases.Single().ProposedFailures.Should().Equal("tool_list_unchanged");
        bad.Cases.Single().ActivePassed.Should().BeTrue();
        bad.NoWorse.Should().BeFalse();
    }

    [Fact]
    public async Task An_evaluation_by_the_proposer_is_refused_and_stores_nothing()
    {
        var (host, skill) = await SeededAsync("# Owl\n\nAnswer briefly.\n", [BriefCase]);
        await using var _ = host;
        var proposed = await ProposeAsync(host, skill, "# Owl\n\nAnswer briefly, please.\n");

        var outcome = await host.Verifier.EvaluateAsync(proposed.Id, proposed.Sha256, new Actor("verifier", Agent.Id));

        outcome.Stored.Should().BeFalse();
        outcome.Refusal.Should().Be(EvaluationRefusals.VerifierIsProposer);
        (await host.ScalarAsync<long>("SELECT count(*) FROM skill_evaluations WHERE version_id = @v", ("v", proposed.Id))).Should().Be(0);
    }

    [Fact]
    public async Task An_evaluation_for_another_digest_an_unknown_version_or_a_finished_version_is_refused()
    {
        var (host, skill) = await SeededAsync("# Owl\n\nAnswer briefly.\n", [BriefCase]);
        await using var _ = host;
        var proposed = await ProposeAsync(host, skill, "# Owl\n\nAnswer briefly, please.\n");
        var rejected = await ProposeAsync(host, skill, "# Owl\n\nAnswer briefly, thanks.\n");
        await host.Store.TransitionAsync(rejected.Id, rejected.Sha256, SkillStates.Rejected, new Actor("operator", "operator"));
        var active = await host.Store.GetActiveAsync(skill);

        (await host.Verifier.EvaluateAsync(proposed.Id, SkillStore.DigestOf("another text"), Verifier)).Refusal.Should().Be(EvaluationRefusals.DigestMismatch);
        (await host.Verifier.EvaluateAsync(Guid.NewGuid(), proposed.Sha256, Verifier)).Refusal.Should().Be(EvaluationRefusals.UnknownVersion);
        (await host.Verifier.EvaluateAsync(rejected.Id, rejected.Sha256, Verifier)).Refusal.Should().Be(EvaluationRefusals.NotEvaluable);
        (await host.Verifier.EvaluateAsync(active.Id, active.Sha256, Verifier)).Refusal.Should().Be(EvaluationRefusals.NotEvaluable);
        (await host.ScalarAsync<long>("SELECT count(*) FROM skill_evaluations e JOIN skill_versions v ON v.id = e.version_id WHERE v.skill = @s", ("s", skill))).Should().Be(0);
    }

    [Fact]
    public async Task A_skill_with_no_named_cases_cannot_be_evaluated_because_that_would_pass_vacuously()
    {
        var (host, skill) = await SeededAsync("# Owl\n\nAnswer briefly.\n", []);
        await using var _ = host;
        var proposed = await ProposeAsync(host, skill, "# Owl\n\nAnswer briefly, please.\n");

        var outcome = await host.Verifier.EvaluateAsync(proposed.Id, proposed.Sha256, Verifier);

        outcome.Refusal.Should().Be(EvaluationRefusals.NoCases);
        outcome.Stored.Should().BeFalse();
    }

    [Fact]
    public async Task An_evaluation_is_found_only_for_the_digest_it_was_made_for()
    {
        var (host, skill) = await SeededAsync("# Owl\n\nAnswer briefly.\n", [BriefCase]);
        await using var _ = host;
        var proposed = await ProposeAsync(host, skill, "# Owl\n\nAnswer briefly, please.\n");
        await host.Verifier.EvaluateAsync(proposed.Id, proposed.Sha256, Verifier);

        (await host.Verifier.GetEvaluationAsync(proposed.Id, proposed.Sha256)).Should().NotBeNull();
        (await host.Verifier.GetEvaluationAsync(proposed.Id, SkillStore.DigestOf("# Owl\n\nEdited after evaluation.\n"))).Should().BeNull();
        (await host.Verifier.GetEvaluationAsync(Guid.NewGuid(), proposed.Sha256)).Should().BeNull();
    }

    [Fact]
    public async Task The_database_keeps_evaluations_immutable_and_bound_to_the_digest_of_the_version()
    {
        var (host, skill) = await SeededAsync("# Owl\n\nAnswer briefly.\n", [BriefCase]);
        await using var _ = host;
        var proposed = await ProposeAsync(host, skill, "# Owl\n\nAnswer briefly, please.\n");
        var evaluation = (await host.Verifier.EvaluateAsync(proposed.Id, proposed.Sha256, Verifier)).Evaluation!;

        await host.Invoking(h => h.ExecuteAsync("UPDATE skill_evaluations SET all_pass = NOT all_pass WHERE id = @id", ("id", evaluation.Id)))
            .Should().ThrowAsync<PostgresException>();
        await host.Invoking(h => h.ExecuteAsync("UPDATE skill_evaluations SET reach = 'Small' WHERE id = @id", ("id", evaluation.Id)))
            .Should().ThrowAsync<PostgresException>();
        await host.Invoking(h => h.ExecuteAsync("DELETE FROM skill_evaluations WHERE id = @id", ("id", evaluation.Id)))
            .Should().ThrowAsync<PostgresException>();
        await host.Invoking(h => h.ExecuteAsync("TRUNCATE skill_evaluations")).Should().ThrowAsync<PostgresException>();
        await host.Invoking(h => h.ExecuteAsync(
                "INSERT INTO skill_evaluations (id, version_id, sha256, active_version_id, active_sha256, verifier_id, verifier_version, reach, reach_reasons, all_pass, no_worse, cases, at) " +
                "SELECT gen_random_uuid(), id, repeat('0', 64), id, sha256, 'skill-verifier', '1', 'Small', '', true, true, '[]', now() FROM skill_versions WHERE id = @id", ("id", proposed.Id)))
            .Should().ThrowAsync<PostgresException>("the stored digest must be the digest of the evaluated version");
        (await host.ScalarAsync<long>("SELECT count(*) FROM skill_evaluations WHERE version_id = @v", ("v", proposed.Id))).Should().Be(1);
    }

    [Fact]
    public async Task The_evaluation_carries_the_reach_estimate()
    {
        var (host, skill) = await SeededAsync("# Owl\n\nAnswer briefly.\n", [BriefCase]);
        await using var _ = host;
        var small = await ProposeAsync(host, skill, "# Owl\n\nAnswer briefly and be kind.\n");
        var wide = await ProposeAsync(host, skill, "# Owl\n\nAnswer briefly. You may read the documents yourself.\n");

        var smallEvaluation = (await host.Verifier.EvaluateAsync(small.Id, small.Sha256, Verifier)).Evaluation!;
        var wideEvaluation = (await host.Verifier.EvaluateAsync(wide.Id, wide.Sha256, Verifier)).Evaluation!;

        smallEvaluation.Reach.Should().Be(ReachLevel.Small);
        smallEvaluation.ReachReasons.Should().BeEmpty();
        wideEvaluation.Reach.Should().Be(ReachLevel.Wide);
        wideEvaluation.ReachReasons.Should().Contain(["topic:read", "topic:documents"]);
        (await host.Verifier.GetEvaluationAsync(wide.Id, wide.Sha256))!.ReachReasons.Should().Contain("topic:read");
    }

    [Fact]
    public async Task The_verifier_has_no_work_token_and_no_way_to_reach_a_household_endpoint()
    {
        // Nothing in this host can reach a core: no CoreClient, no HTTP client factory. The verifier still runs.
        var (host, skill) = await SeededAsync("# Owl\n\nAnswer briefly.\n", [BriefCase]);
        await using var _ = host;
        using (var scope = host.Scope())
        {
            scope.ServiceProvider.GetService(typeof(CoreClient)).Should().BeNull();
            scope.ServiceProvider.GetService(typeof(IHttpClientFactory)).Should().BeNull();
        }

        var proposed = await ProposeAsync(host, skill, "# Owl\n\nAnswer briefly, please.\n");
        (await host.Verifier.EvaluateAsync(proposed.Id, proposed.Sha256, Verifier)).Stored.Should().BeTrue();

        const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var reachable = new[] { typeof(SkillVerifier), typeof(SkillCaseLoader), typeof(IVerifierModel) }
            .SelectMany(t => t.GetConstructors(All).SelectMany(c => c.GetParameters().Select(p => p.ParameterType))
                .Concat(t.GetFields(All).Select(f => f.FieldType))
                .Concat(t.GetMethods(All).SelectMany(m => m.GetParameters().Select(p => p.ParameterType)))
                .Concat(t.GetMethods(All).Select(m => m.ReturnType)))
            .ToArray();
        reachable.Should().NotContain(t => t == typeof(CoreClient) || t == typeof(HttpClient) || t == typeof(IHttpClientFactory) || t.Namespace == "DomusMind.Agents.Contracts");
        typeof(IVerifierModel).GetMethods().SelectMany(m => m.GetParameters()).Select(p => p.Name!.ToLowerInvariant())
            .Where(n => n != "cancellationtoken")
            .Should().NotContain(n => n.Contains("token", StringComparison.Ordinal) || n.Contains("credential", StringComparison.Ordinal));
    }
}
