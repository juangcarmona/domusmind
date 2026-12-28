using System.Text.RegularExpressions;

namespace DomusMind.ArchitectureTests;

/// <summary>ADR-0022 decision 3: every Platform agent route sits under the agent route group, in a use-case file with its handler.</summary>
public sealed class AgentRouteGroupTests
{
    private static string[] PlatformSources() =>
        RepositoryPaths.SourceFiles(Path.Combine(RepositoryPaths.Backend, "DomusMind.Modules.Platform"))
            .Where(f => !f.Contains("/Migrations/", StringComparison.Ordinal))
            .ToArray();

    [Fact]
    public void Platform_agent_routes_use_the_route_group_not_literal_paths()
    {
        var sources = PlatformSources();
        sources.Length.Should().BeGreaterThan(10, "a scan over zero files would pass vacuously");

        var literal = sources.Where(f => Regex.IsMatch(File.ReadAllText(f), @"\.Map(?:Get|Post|Put|Patch|Delete)\(\s*""/api/agent/")).ToArray();

        literal.Should().BeEmpty("agent routes go through MapAgentRoutes so the principal filter cannot be skipped");
    }

    [Fact]
    public void Every_agent_endpoint_is_in_a_use_case_file_with_its_handler()
    {
        var endpoints = PlatformSources()
            .Where(f => !Path.GetFileName(f).Equals("AgentRoutes.cs", StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f).Contains("MapAgentRoutes(", StringComparison.Ordinal))
            .ToArray();

        endpoints.Length.Should().BeGreaterThanOrEqualTo(5, "token, claim, heartbeat, complete and fail exist; a scan over none would pass vacuously");
        foreach (var file in endpoints)
        {
            var text = File.ReadAllText(file);
            text.Should().Contain("MapEndpoint(", $"{file} is a use-case file");
            text.Should().Contain("internal sealed class Handler", $"{file} holds the handler of its endpoint");
            Path.GetDirectoryName(file)!.Should().EndWith("Agents", "agent use cases live in the Agents folder");
        }
    }

    [Fact]
    public void Item_routes_never_call_the_lease_check_themselves()
    {
        var offenders = PlatformSources().Where(f => File.ReadAllText(f).Contains("WorkCall.CheckAsync", StringComparison.Ordinal))
            .Select(Path.GetFileName).ToArray();

        offenders.Should().BeSubsetOf(["AgentAuthority.cs"], "the principal is derived by the route group filter, never by a handler");
    }

    [Theory]
    [InlineData("Agents/DelegateWork.cs", "MapAgentRoutes()")]
    [InlineData("Agents/ReadChildResult.cs", "MapAgentRoutes()")]
    [InlineData("Requests/CancelWork.cs", "/api/agent-requests/{id:guid}/cancel")]
    public void The_work_tree_use_cases_are_one_file_each_with_their_endpoint_and_handler(string relative, string route)
    {
        var file = PlatformSources().SingleOrDefault(f => f.EndsWith("/" + relative, StringComparison.Ordinal));

        file.Should().NotBeNull($"{relative} is the use case file (ADR-0026)");
        var text = File.ReadAllText(file!);
        text.Should().Contain("MapEndpoint(").And.Contain(route).And.Contain("internal sealed class Handler");
        System.Text.RegularExpressions.Regex.Matches(text, "internal sealed class Handler").Count.Should().Be(1);
    }

    /// <summary>
    /// ADR-0022 decision 3 for module routes: a module outside Platform cannot use the Platform route group, so every file that maps
    /// an <c>/api/agent/</c> path must at least require the work-token policy and read its subject from the validated token.
    /// </summary>
    [Fact]
    public void Module_agent_routes_require_the_work_token_policy_and_read_the_subject_from_the_token()
    {
        var modules = Directory.GetDirectories(RepositoryPaths.Backend, "DomusMind.Modules.*")
            .Where(d => !d.EndsWith("DomusMind.Modules.Platform", StringComparison.Ordinal))
            .Where(d => !d.EndsWith(".Contracts", StringComparison.Ordinal))
            .ToArray();
        var routeFiles = modules
            .SelectMany(RepositoryPaths.SourceFiles)
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"""/api/agent/"))
            .ToArray();

        routeFiles.Length.Should().BeGreaterThanOrEqualTo(8, "the knowledge module maps at least eight agent routes; a scan over none would pass vacuously");
        foreach (var file in routeFiles)
        {
            var text = File.ReadAllText(file);
            text.Should().Contain("RequireAuthorization(AgentWorkAccess.Policy)", $"{file} maps an agent route, which only a live work token may call");
            text.Should().Contain("AgentWorkAccess.SubjectOf(", $"{file} reads the acting member from the validated token, never from the request body");
        }
    }
}
