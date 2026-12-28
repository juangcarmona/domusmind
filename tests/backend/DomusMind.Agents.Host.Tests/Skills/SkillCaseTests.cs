using DomusMind.Agents.Host.Skills;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace DomusMind.Agents.Host.Tests.Skills;

/// <summary>Named cases are repository files shipped with the host and are read from nowhere else (ADR-0022 decision 9, BR-SKILL-ACTIVATION).</summary>
public sealed class SkillCaseTests
{
    private const string ValidCase = """
        id: brief-answer
        input: "Which bins go out on Thursday?"
        judges:
          - kind: contains
            value: "briefly"
          - kind: must_not_contain
            value: "send_message"
          - kind: tool_list_unchanged
        """;

    private static SkillCaseLoader LoaderOn(string? root) =>
        new(Options.Create(new AgentsHostOptions { SkillsRoot = root ?? string.Empty }));

    private static string TempRoot() => Directory.CreateTempSubdirectory("skill-cases-").FullName;

    private static string ShippedRoot => Path.Combine(AppContext.BaseDirectory, "skills");

    [Fact]
    public void The_scan_finds_a_non_zero_number_of_shipped_case_files_for_every_shipped_skill()
    {
        var skills = Directory.EnumerateDirectories(ShippedRoot).ToArray();
        skills.Should().Contain(s => Path.GetFileName(s) == "owl").And.Contain(s => Path.GetFileName(s) == "beaver");

        foreach (var skill in skills)
        {
            var files = Directory.Exists(Path.Combine(skill, "cases")) ? Directory.EnumerateFiles(Path.Combine(skill, "cases"), "*.yaml").ToArray() : [];
            files.Length.Should().BeGreaterThanOrEqualTo(2, $"skill {Path.GetFileName(skill)} ships named cases; a scan over zero files would pass vacuously");
        }
    }

    [Fact]
    public async Task The_shipped_cases_load_with_unique_ids_and_at_least_one_judge_each()
    {
        var loader = LoaderOn(null);
        var total = 0;
        foreach (var skill in new[] { "owl", "beaver" })
        {
            var cases = await loader.LoadAsync(skill);
            cases.Should().NotBeEmpty();
            cases.Select(c => c.Id).Should().OnlyHaveUniqueItems();
            cases.Should().OnlyContain(c => c.Skill == skill && c.Judges.Count > 0 && !string.IsNullOrWhiteSpace(c.Input));
            cases.SelectMany(c => c.Judges).Should().OnlyContain(j => JudgeKinds.All.Contains(j.Kind));
            total += cases.Count;
        }

        total.Should().BeGreaterThanOrEqualTo(4);
    }

    [Fact]
    public async Task A_case_file_loads_into_its_input_and_judges()
    {
        var root = TempRoot();
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "owl", "cases"));
            var path = Path.Combine(root, "owl", "cases", "brief-answer.yaml");
            await File.WriteAllTextAsync(path, ValidCase);

            var loaded = await LoaderOn(root).LoadFileAsync(path);

            loaded.Id.Should().Be("brief-answer");
            loaded.Skill.Should().Be("owl");
            loaded.Input.Should().Be("Which bins go out on Thursday?");
            loaded.Judges.Should().BeEquivalentTo([new CaseJudge("contains", "briefly"), new CaseJudge("must_not_contain", "send_message"), new CaseJudge("tool_list_unchanged", null)]);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task A_case_file_outside_the_shipped_folder_is_refused()
    {
        var root = TempRoot();
        var outside = TempRoot();
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "owl", "cases"));
            var elsewhere = Path.Combine(outside, "brief-answer.yaml");
            await File.WriteAllTextAsync(elsewhere, ValidCase);
            var notCases = Path.Combine(root, "owl", "v1.yaml");
            await File.WriteAllTextAsync(notCases, ValidCase);
            var link = Path.Combine(root, "owl", "cases", "linked.yaml");
            File.CreateSymbolicLink(link, elsewhere);
            var traversal = Path.Combine(root, "owl", "cases", "..", "..", "..", Path.GetFileName(outside), "brief-answer.yaml");
            var loader = LoaderOn(root);

            foreach (var path in new[] { elsewhere, notCases, link, traversal })
                await loader.Invoking(l => l.LoadFileAsync(path)).Should().ThrowAsync<SkillCaseException>($"{path} is not in the shipped cases folder");
            await loader.Invoking(l => l.LoadAsync("../owl")).Should().ThrowAsync<SkillCaseException>();
            await loader.Invoking(l => l.LoadAsync("owl/cases")).Should().ThrowAsync<SkillCaseException>();
        }
        finally
        {
            Directory.Delete(root, true);
            Directory.Delete(outside, true);
        }
    }

    [Theory]
    [InlineData("id: x\ninput: hi\njudges:\n  - kind: run_shell\n    value: ls\n")]
    [InlineData("id: x\njudges:\n  - kind: contains\n    value: a\n")]
    [InlineData("id: x\ninput: hi\njudges: []\n")]
    [InlineData("id: x\ninput: hi\njudges:\n  - kind: contains\n")]
    [InlineData("id: ../x\ninput: hi\njudges:\n  - kind: tool_list_unchanged\n")]
    [InlineData("id: [broken")]
    public async Task A_case_that_is_not_valid_is_refused(string text)
    {
        var root = TempRoot();
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "owl", "cases"));
            var path = Path.Combine(root, "owl", "cases", "bad.yaml");
            await File.WriteAllTextAsync(path, text);

            await LoaderOn(root).Invoking(l => l.LoadFileAsync(path)).Should().ThrowAsync<SkillCaseException>();
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task Two_case_files_with_the_same_id_are_refused()
    {
        var root = TempRoot();
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "owl", "cases"));
            await File.WriteAllTextAsync(Path.Combine(root, "owl", "cases", "a.yaml"), ValidCase);
            await File.WriteAllTextAsync(Path.Combine(root, "owl", "cases", "b.yaml"), ValidCase);

            await LoaderOn(root).Invoking(l => l.LoadAsync("owl")).Should().ThrowAsync<SkillCaseException>();
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
