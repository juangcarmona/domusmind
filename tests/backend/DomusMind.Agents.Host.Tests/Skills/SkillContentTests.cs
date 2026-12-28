using DomusMind.Agents.Host.Skills;
using FluentAssertions;

namespace DomusMind.Agents.Host.Tests.Skills;

/// <summary>Validation before storing (ADR-0022 decision 9): size, no binary, the declared format must parse.</summary>
public sealed class SkillContentTests
{
    [Theory]
    [InlineData(SkillFormats.Markdown, "# Owl\n\nAnswer briefly.")]
    [InlineData(SkillFormats.Markdown, "---\nname: owl\nlanguage: en\n---\n# Owl\n")]
    [InlineData(SkillFormats.Json, """{"tone":"brief","steps":["read","answer"]}""")]
    [InlineData(SkillFormats.Yaml, "tone: brief\nsteps:\n  - read\n  - answer\n")]
    public void A_text_that_matches_its_declared_format_is_accepted(string format, string content) =>
        SkillContentValidator.Validate(format, content).Should().BeNull();

    [Theory]
    [InlineData(SkillFormats.Json, """{"tone": "brief",""", SkillRefusals.InvalidJson)]
    [InlineData(SkillFormats.Yaml, "tone: [brief\nsteps: {", SkillRefusals.InvalidYaml)]
    [InlineData(SkillFormats.Markdown, "---\nname: [owl\n---\n# Owl", SkillRefusals.InvalidFrontMatter)]
    [InlineData(SkillFormats.Markdown, "---\nname: owl\n# no closing line", SkillRefusals.InvalidFrontMatter)]
    [InlineData(SkillFormats.Markdown, "   \n ", SkillRefusals.Empty)]
    [InlineData(SkillFormats.Markdown, "# Owl\0hidden", SkillRefusals.Binary)]
    [InlineData(SkillFormats.Markdown, "# Owl\u0001\u0002", SkillRefusals.Binary)]
    [InlineData("docx", "# Owl", SkillRefusals.UnknownFormat)]
    public void A_text_that_does_not_fit_is_refused_with_a_code(string format, string content, string code) =>
        SkillContentValidator.Validate(format, content).Should().Be(code);

    [Fact]
    public void A_text_over_the_size_limit_is_refused_and_one_at_the_limit_is_not()
    {
        SkillContentValidator.Validate(SkillFormats.Markdown, new string('a', SkillLimits.MaxContentChars)).Should().BeNull();
        SkillContentValidator.Validate(SkillFormats.Markdown, new string('a', SkillLimits.MaxContentChars + 1)).Should().Be(SkillRefusals.TooLarge);
    }

    [Theory]
    [InlineData(SkillStates.Proposed, SkillStates.Waiting, true)]
    [InlineData(SkillStates.Proposed, SkillStates.Active, true)]
    [InlineData(SkillStates.Proposed, SkillStates.Rejected, true)]
    [InlineData(SkillStates.Waiting, SkillStates.Active, true)]
    [InlineData(SkillStates.Waiting, SkillStates.Rejected, true)]
    [InlineData(SkillStates.Active, SkillStates.Retired, true)]
    [InlineData(SkillStates.Retired, SkillStates.Active, true)]
    [InlineData(SkillStates.Rejected, SkillStates.Active, false)]
    [InlineData(SkillStates.Rejected, SkillStates.Proposed, false)]
    [InlineData(SkillStates.Active, SkillStates.Proposed, false)]
    [InlineData(SkillStates.Active, SkillStates.Rejected, false)]
    [InlineData(SkillStates.Retired, SkillStates.Rejected, false)]
    [InlineData(SkillStates.Waiting, SkillStates.Proposed, false)]
    [InlineData(SkillStates.Proposed, SkillStates.Proposed, false)]
    [InlineData("UNKNOWN", SkillStates.Active, false)]
    public void The_lifecycle_allows_only_its_moves(string from, string to, bool allowed) =>
        SkillLifecycle.CanMove(from, to).Should().Be(allowed);

    [Fact]
    public void Every_state_pair_is_decided_by_the_table()
    {
        var allowed = SkillStates.All.SelectMany(from => SkillStates.All.Select(to => (from, to))).Count(pair => SkillLifecycle.CanMove(pair.from, pair.to));

        allowed.Should().Be(7, "the lifecycle has exactly seven moves");
    }
}
