using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Skills;
using FluentAssertions;

namespace DomusMind.Agents.Host.Tests.Skills;

/// <summary>
/// Rollback makes an earlier stored version active again, and the post-activation check does the same when the active version does
/// worse than the one it replaced (ADR-0022 decision 9, BR-SKILL-ACTIVATION). Content, grants and history stay as they were, and a skill
/// never has more than one active version. The model is scripted; the store is the real one on PostgreSQL.
/// </summary>
public sealed class SkillRollbackTests(AgentsDatabase database) : IClassFixture<AgentsDatabase>
{
    private const string First = "# Owl\n\nAnswer briefly.\n";
    private const string Second = "# Owl\n\nAnswer briefly and use short sentences.\n";

    private const string BriefCase = """
        id: brief-answer
        input: "Which bins go out on Thursday?"
        judges:
          - kind: contains
            value: "briefly"
        """;

    private sealed class RecordingNotices : ISkillNotices
    {
        public List<OperatorNoticeRequest> Written { get; } = [];

        public Task WriteAsync(string workToken, Guid itemId, OperatorNoticeRequest notice, CancellationToken cancellationToken)
        {
            lock (Written) Written.Add(notice);
            return Task.CompletedTask;
        }
    }

    private sealed record Setup(SkillStoreHost Host, SkillWork Work, RecordingNotices Notices, string Skill, Func<bool> Degraded, Action<bool> Degrade) : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => Host.DisposeAsync();

        public async Task<SkillVersionView> VersionAsync(int number) =>
            (await Host.Store.GetVersionAsync(await Host.ScalarAsync<Guid>("SELECT id FROM skill_versions WHERE skill = @s AND number = @n", ("s", Skill), ("n", number))))!;

        /// <summary>Version 2 activated automatically, so version 1 is retired.</summary>
        public async Task<(SkillVersionView First, SkillVersionView Second)> ActivateSecondAsync()
        {
            var outcome = await Work.HandleAsync(SkillWorkKinds.Proposal,
                new SkillWorkInput(SkillActions.Propose, Skill, null, null, SkillFormats.Markdown, Second, "Shorter sentences", SkillActorKinds.Agent, Skill, true),
                "t", Guid.NewGuid(), CancellationToken.None);
            outcome.Should().Be(SkillWorkOutcomes.Activated);
            Notices.Written.Clear();
            return (await VersionAsync(1), await VersionAsync(2));
        }

        public Task<string> RollbackAsync(SkillVersionView target, string actorKind = SkillActorKinds.Operator, string? digest = null) =>
            Work.HandleAsync(SkillWorkKinds.Decision,
                new SkillWorkInput(SkillActions.Rollback, Skill, target.Id, digest ?? target.Sha256, null, null, null, actorKind, "operator-1", false),
                "t", Guid.NewGuid(), CancellationToken.None);

        public Task<string> CheckAsync(SkillVersionView active, string actorKind = SkillActorKinds.Product, string? digest = null) =>
            Work.HandleAsync(SkillWorkKinds.Decision,
                new SkillWorkInput(SkillActions.Check, Skill, active.Id, digest ?? active.Sha256, null, null, null, actorKind, "post-activation-check", false),
                "t", Guid.NewGuid(), CancellationToken.None);

        public Task<long> ActiveCountAsync() => Host.ScalarAsync<long>("SELECT count(*) FROM skill_versions WHERE skill = @s AND state = 'ACTIVE'", ("s", Skill));

        public Task<long> EventCountAsync() =>
            Host.ScalarAsync<long>("SELECT count(*) FROM skill_events e JOIN skill_versions v ON v.id = e.version_id WHERE v.skill = @s", ("s", Skill));

        public Task<long> SkillRowCountAsync() => Host.ScalarAsync<long>("SELECT count(*) FROM skills");
    }

    private async Task<Setup> StartAsync()
    {
        var skill = $"agent-{Guid.NewGuid():N}"[..18];
        var degraded = false;
        // When degraded, the second version's text no longer produces an answer that passes the case.
        var model = new ScriptedVerifierModel((instructions, _) =>
            degraded && instructions.Contains("short sentences", StringComparison.Ordinal) ? new VerifierReply("Okay.", []) : new VerifierReply(instructions, []));
        var host = await SkillStoreHost.StartAsync(database, model, ($"{skill}/v1.md", First), ($"{skill}/cases/brief.yaml", BriefCase));
        (await host.Seeder.SeedAsync()).Seeded.Should().Contain(skill);
        var notices = new RecordingNotices();
        return new Setup(host, new SkillWork(host.Store, host.Verifier, notices), notices, skill, () => degraded, value => degraded = value);
    }

    [Fact]
    public async Task The_operator_rolls_back_to_the_earlier_stored_content_and_the_current_version_is_retired()
    {
        await using var s = await StartAsync();
        var (first, second) = await s.ActivateSecondAsync();
        var events = await s.EventCountAsync();
        var skillRows = await s.SkillRowCountAsync();

        var outcome = await s.RollbackAsync(first);

        outcome.Should().Be(SkillWorkOutcomes.Applied);
        var active = await s.Host.Store.GetActiveAsync(s.Skill);
        active.Id.Should().Be(first.Id);
        active.Content.Should().Be(First, "the stored content of the earlier version, unchanged");
        active.Sha256.Should().Be(first.Sha256);
        (await s.VersionAsync(2)).State.Should().Be(SkillStates.Retired);
        (await s.VersionAsync(2)).Sha256.Should().Be(second.Sha256, "history is kept");
        (await s.ActiveCountAsync()).Should().Be(1);
        (await s.EventCountAsync()).Should().Be(events + 2, "one event for the retired version and one for the restored one; none is removed");
        (await s.SkillRowCountAsync()).Should().Be(skillRows);
        (await s.Host.ScalarAsync<string>(
            "SELECT actor_kind || ':' || actor_id FROM skill_events WHERE version_id = @v AND to_state = 'ACTIVE' ORDER BY at DESC LIMIT 1", ("v", first.Id)))
            .Should().Be("operator:operator-1");
    }

    [Theory]
    [InlineData(SkillActorKinds.Manager)]
    [InlineData(SkillActorKinds.Agent)]
    [InlineData(SkillActorKinds.Verifier)]
    [InlineData(SkillActorKinds.Product)]
    [InlineData("unknown")]
    public async Task Only_the_operator_rolls_back_and_anyone_else_changes_nothing(string actorKind)
    {
        await using var s = await StartAsync();
        var (first, second) = await s.ActivateSecondAsync();
        var events = await s.EventCountAsync();

        var outcome = await s.RollbackAsync(first, actorKind);

        outcome.Should().Be(SkillWorkOutcomes.RefusedPrefix + "actor_not_allowed");
        (await s.Host.Store.GetActiveAsync(s.Skill)).Id.Should().Be(second.Id);
        (await s.EventCountAsync()).Should().Be(events);
        (await s.ActiveCountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task A_rollback_names_an_exact_retired_earlier_version_with_its_digest()
    {
        await using var s = await StartAsync();
        var (first, second) = await s.ActivateSecondAsync();

        (await s.RollbackAsync(first, digest: new string('0', 64))).Should().Be(SkillWorkOutcomes.RefusedPrefix + SkillTransitionCodes.DigestMismatch);
        (await s.RollbackAsync(second)).Should().Be(SkillWorkOutcomes.RefusedPrefix + "not_earlier", "the active version is not earlier than itself");
        (await s.Work.HandleAsync(SkillWorkKinds.Decision,
            new SkillWorkInput(SkillActions.Rollback, s.Skill, Guid.NewGuid(), first.Sha256, null, null, null, SkillActorKinds.Operator, "operator-1", false),
            "t", Guid.NewGuid(), CancellationToken.None)).Should().Be(SkillWorkOutcomes.RefusedPrefix + SkillTransitionCodes.UnknownVersion);
        (await s.Host.Store.GetActiveAsync(s.Skill)).Id.Should().Be(second.Id);
        (await s.ActiveCountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task A_rollback_never_moves_forward_to_a_later_retired_version()
    {
        await using var s = await StartAsync();
        var (first, second) = await s.ActivateSecondAsync();
        (await s.RollbackAsync(first)).Should().Be(SkillWorkOutcomes.Applied);

        var outcome = await s.RollbackAsync(second);

        outcome.Should().Be(SkillWorkOutcomes.RefusedPrefix + "not_earlier");
        (await s.Host.Store.GetActiveAsync(s.Skill)).Id.Should().Be(first.Id);
        (await s.ActiveCountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task A_rejected_version_cannot_be_rolled_back_to()
    {
        await using var s = await StartAsync();
        var (_, _) = await s.ActivateSecondAsync();
        var rejected = (await s.Host.Store.ProposeAsync(s.Skill, SkillFormats.Markdown, "# Owl\n\nSomething else.\n", "x", new Actor("agent", s.Skill))).Version!;
        await s.Host.Store.TransitionAsync(rejected.Id, rejected.Sha256, SkillStates.Rejected, new Actor("operator", "operator-1"));

        var outcome = await s.RollbackAsync(rejected);

        outcome.Should().Be(SkillWorkOutcomes.RefusedPrefix + SkillTransitionCodes.IllegalMove);
        (await s.ActiveCountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task The_check_leaves_a_version_alone_when_no_case_is_worse_than_before()
    {
        await using var s = await StartAsync();
        var (_, second) = await s.ActivateSecondAsync();
        var events = await s.EventCountAsync();

        var outcome = await s.CheckAsync(second);

        outcome.Should().Be(SkillWorkOutcomes.Checked);
        (await s.Host.Store.GetActiveAsync(s.Skill)).Id.Should().Be(second.Id);
        (await s.EventCountAsync()).Should().Be(events);
        s.Notices.Written.Should().BeEmpty();
        (await s.ActiveCountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task The_check_returns_to_the_earlier_version_and_tells_the_operator_when_a_case_is_worse()
    {
        await using var s = await StartAsync();
        var (first, second) = await s.ActivateSecondAsync();
        s.Degrade(true);

        var outcome = await s.CheckAsync(second);

        outcome.Should().Be(SkillWorkOutcomes.RolledBack);
        var active = await s.Host.Store.GetActiveAsync(s.Skill);
        active.Id.Should().Be(first.Id);
        active.Content.Should().Be(First);
        (await s.VersionAsync(2)).State.Should().Be(SkillStates.Retired);
        (await s.ActiveCountAsync()).Should().Be(1);
        (await s.Host.ScalarAsync<string>(
            "SELECT actor_kind || ':' || actor_id FROM skill_events WHERE version_id = @v AND to_state = 'ACTIVE' ORDER BY at DESC LIMIT 1", ("v", first.Id)))
            .Should().Be("product:post-activation-check");
        var notice = s.Notices.Written.Should().ContainSingle().Subject;
        notice.Kind.Should().Be(OperatorNoticeKinds.SkillRolledBack);
        notice.VersionId.Should().Be(second.Id);
        notice.Digest.Should().Be(second.Sha256);
        notice.Reasons.Should().Contain("worse_case");
    }

    [Fact]
    public async Task The_check_is_refused_for_a_version_that_is_not_active_or_has_nothing_earlier_or_is_not_from_the_product()
    {
        await using var s = await StartAsync();
        var first = await s.VersionAsync(1);
        (await s.CheckAsync(first)).Should().Be(SkillWorkOutcomes.RefusedPrefix + "no_earlier_version");

        var (_, second) = await s.ActivateSecondAsync();
        (await s.CheckAsync(second, SkillActorKinds.Operator)).Should().Be(SkillWorkOutcomes.RefusedPrefix + "actor_not_allowed");
        (await s.CheckAsync(second, digest: new string('0', 64))).Should().Be(SkillWorkOutcomes.RefusedPrefix + SkillTransitionCodes.DigestMismatch);
        (await s.RollbackAsync(first)).Should().Be(SkillWorkOutcomes.Applied);
        (await s.CheckAsync(second)).Should().Be(SkillWorkOutcomes.RefusedPrefix + "not_active");
        (await s.Host.Store.GetActiveAsync(s.Skill)).Id.Should().Be(first.Id);
        (await s.ActiveCountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Only_skill_decision_work_can_roll_back_or_check()
    {
        await using var s = await StartAsync();
        var (first, second) = await s.ActivateSecondAsync();

        var asProposal = await s.Work.HandleAsync(SkillWorkKinds.Proposal,
            new SkillWorkInput(SkillActions.Rollback, s.Skill, first.Id, first.Sha256, null, null, null, SkillActorKinds.Operator, "operator-1", false),
            "t", Guid.NewGuid(), CancellationToken.None);

        asProposal.Should().Be(SkillWorkOutcomes.RefusedPrefix + "action_not_allowed");
        (await s.Host.Store.GetActiveAsync(s.Skill)).Id.Should().Be(second.Id);
    }
}
