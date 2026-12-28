using DomusMind.Agents.Host.Skills;
using FluentAssertions;

namespace DomusMind.Agents.Host.Tests.Skills;

/// <summary>
/// The activation policy (ADR-0022 decision 9, BR-SKILL-ACTIVATION) as a table: a small version that does no worse on every case
/// activates only with the switch on; every other valid version that passes waits for a person; invalid or failing is rejected.
/// </summary>
public sealed class ActivationPolicyTests
{
    private static SkillEvaluationView Evaluation(ReachLevel reach, bool allPass, bool noWorse) => new(
        Guid.NewGuid(), Guid.NewGuid(), new string('a', 64), Guid.NewGuid(), new string('b', 64), "skill-verifier", SkillVerifier.Version,
        reach, reach == ReachLevel.Small ? [] : [ReachReasons.NotTextOnly], allPass, noWorse, [], DateTimeOffset.UnixEpoch);

    [Theory]
    [InlineData("Small", true, true, false, "Wait")]
    [InlineData("Small", true, true, true, "Activate")]
    [InlineData("Wide", true, true, true, "Wait")]
    [InlineData("Wide", true, true, false, "Wait")]
    [InlineData("Small", false, false, true, "Reject")]
    [InlineData("Small", false, false, false, "Reject")]
    [InlineData("Wide", false, false, true, "Reject")]
    [InlineData("Small", true, false, true, "Wait")]
    public void The_table_of_reach_results_and_switch(string reach, bool allPass, bool noWorse, bool switchOn, string expected)
    {
        ActivationPolicy.Decide(Evaluation(Enum.Parse<ReachLevel>(reach), allPass, noWorse), switchOn).Should().Be(Enum.Parse<ActivationDecision>(expected));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void No_evaluation_is_rejected_whatever_the_switch_says(bool switchOn)
    {
        ActivationPolicy.Decide(null, switchOn).Should().Be(ActivationDecision.Reject);
    }

    [Fact]
    public void Only_small_with_the_switch_on_ever_activates_without_a_person()
    {
        var activating = from reach in Enum.GetValues<ReachLevel>()
                         from allPass in new[] { true, false }
                         from noWorse in new[] { true, false }
                         from switchOn in new[] { true, false }
                         where ActivationPolicy.Decide(Evaluation(reach, allPass, noWorse), switchOn) == ActivationDecision.Activate
                         select (reach, allPass, noWorse, switchOn);

        activating.Should().Equal([(ReachLevel.Small, true, true, true)]);
    }
}
