using System.Text.RegularExpressions;

namespace DomusMind.ArchitectureTests;

/// <summary>
/// ADR-0022 decision 9 and ADR-0026 for governed skill changes: each use case is one file with its endpoint and handler, the agent can only
/// propose, and the people-facing routes sit outside the agent route group behind the operator or manager check.
/// </summary>
public sealed class SkillGovernanceArchitectureTests
{
    private static string PlatformDir => Path.Combine(RepositoryPaths.Backend, "DomusMind.Modules.Platform");

    private static string HostDir => Path.Combine(RepositoryPaths.Backend, "DomusMind.Agents.Host");

    private static string[] PlatformSources() => [.. RepositoryPaths.SourceFiles(PlatformDir).Where(f => !f.Contains("/Migrations/", StringComparison.Ordinal))];

    private static string UseCase(string relative)
    {
        var file = PlatformSources().SingleOrDefault(f => f.EndsWith("/" + relative, StringComparison.Ordinal));
        file.Should().NotBeNull($"{relative} is a use case file (ADR-0026)");
        return File.ReadAllText(file!);
    }

    [Theory]
    [InlineData("Agents/ProposeSkillVersion.cs")]
    [InlineData("Agents/WriteOperatorNotice.cs")]
    [InlineData("Skills/DecideSkillVersion.cs")]
    [InlineData("Skills/SetAutoActivation.cs")]
    [InlineData("Skills/ListOperatorNotices.cs")]
    public void Each_skill_use_case_is_one_file_with_its_endpoint_and_its_handler(string relative)
    {
        PlatformSources().Length.Should().BeGreaterThan(30, "a scan over zero files would pass vacuously");

        var text = UseCase(relative);

        text.Should().Contain("MapEndpoint(");
        Regex.Matches(text, "internal sealed class Handler").Count.Should().Be(1);
    }

    [Theory]
    [InlineData("Agents/ProposeSkillVersion.cs", "MapAgentRoutes().MapWorkItemRoutes()")]
    [InlineData("Agents/WriteOperatorNotice.cs", "MapAgentRoutes().MapWorkItemRoutes()")]
    public void The_agent_endpoints_use_the_agent_route_group_and_name_no_state_or_approval(string relative, string group)
    {
        var text = UseCase(relative);

        text.Should().Contain(group);
        text.Should().NotContain("Approve").And.NotContain("Activate(");
    }

    [Theory]
    [InlineData("Skills/DecideSkillVersion.cs", "/api/platform/skill-versions/{versionId:guid}/decision")]
    [InlineData("Skills/SetAutoActivation.cs", "/api/platform/skill-activation")]
    [InlineData("Skills/ListOperatorNotices.cs", "/api/platform/operator-notices")]
    public void The_people_routes_are_outside_the_agent_group_and_require_a_signed_in_user(string relative, string route)
    {
        var text = UseCase(relative);

        text.Should().Contain(route).And.Contain(".RequireAuthorization()");
        text.Should().NotContain("MapAgentRoutes").And.NotContain("AgentHostAuth");
    }

    [Theory]
    [InlineData("Skills/SetAutoActivation.cs")]
    [InlineData("Skills/ListOperatorNotices.cs")]
    [InlineData("Skills/DecideSkillVersion.cs")]
    public void The_people_use_cases_check_the_operator_inside_the_handler(string relative)
    {
        UseCase(relative).Should().Contain("IPlatformOperators");
    }

    [Fact]
    public void The_activation_policy_is_a_pure_function_with_no_io()
    {
        var file = RepositoryPaths.SourceFiles(HostDir).Single(f => Path.GetFileName(f) == "ActivationPolicy.cs");
        var text = File.ReadAllText(file);

        text.Should().Contain("static class ActivationPolicy");
        new[] { "HttpClient", "DbContext", "File.", "Environment.GetEnvironmentVariable", "IConfiguration", "IOptions", "CoreClient" }
            .Should().OnlyContain(forbidden => !text.Contains(forbidden, StringComparison.Ordinal));
    }

    [Fact]
    public void No_skill_code_reaches_a_repository_ci_or_deployment_client()
    {
        var skillFiles = RepositoryPaths.SourceFiles(HostDir).Where(f => f.Contains("/Skills/", StringComparison.Ordinal)).ToArray();
        var platformSkillFiles = PlatformSources().Where(f => f.Contains("/Skills/", StringComparison.Ordinal) || Path.GetFileName(f).Contains("Skill", StringComparison.Ordinal)).ToArray();
        skillFiles.Length.Should().BeGreaterThanOrEqualTo(8);
        platformSkillFiles.Length.Should().BeGreaterThanOrEqualTo(5);

        var offenders = skillFiles.Concat(platformSkillFiles)
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"Octokit|LibGit2|GitHub|git\s+(push|commit)|Process\.Start|kubectl|docker\s", RegexOptions.IgnoreCase))
            .Select(Path.GetFileName).ToArray();

        offenders.Should().BeEmpty("family use holds no development power: no git, GitHub or deployment client (BR-NO-CIRCULAR-AUTOMATION)");
    }
}
