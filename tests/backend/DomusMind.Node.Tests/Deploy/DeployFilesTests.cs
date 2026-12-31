using System.Text.RegularExpressions;
using DomusMind.Node.Policy;

namespace DomusMind.Node.Tests.Deploy;

/// <summary>ADR-0019 decision 4: confinement is applied from outside the program, so the unit file is tested like code.</summary>
public sealed partial class DeployFilesTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "DomusMind.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("repository root not found");
    }

    private static string DeployPath(string name) => Path.Combine(Root(), "deploy", "node", name);

    private static List<(string Section, string Key, string Value)> Directives(string text)
    {
        var result = new List<(string, string, string)>();
        var section = "";
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] is '#' or ';')
            {
                continue;
            }

            if (line[0] == '[' && line[^1] == ']')
            {
                section = line[1..^1];
                continue;
            }

            var eq = line.IndexOf('=');
            result.Add((section, line[..eq], line[(eq + 1)..]));
        }

        return result;
    }

    private static string Unit() => File.ReadAllText(DeployPath("domusmind-node.service"));

    private static string Value(string key) =>
        Directives(Unit()).Where(d => d.Section == "Service" && d.Key == key).Select(d => d.Value).Should().ContainSingle($"{key} is set once").Subject;

    [Fact]
    public void The_unit_file_exists_and_has_the_three_sections()
    {
        Directives(Unit()).Select(d => d.Section).Distinct().Should().Equal("Unit", "Service", "Install");
    }

    [Fact]
    public void The_unit_file_has_the_sandbox_directives_of_adr_0019()
    {
        Value("NoNewPrivileges").Should().Be("yes");
        Value("ProtectSystem").Should().Be("strict");
        Value("ProtectHome").Should().Be("yes");
        Value("PrivateTmp").Should().Be("yes");
        Value("PrivateDevices").Should().Be("yes");
        var filters = Directives(Unit()).Where(d => d.Key == "SystemCallFilter").Select(d => d.Value).ToArray();
        filters.Should().Contain("@system-service").And.Contain(f => f.StartsWith("~@privileged"));
        Value("SystemCallArchitectures").Should().Be("native");
        Value("CapabilityBoundingSet").Should().BeEmpty();
        Value("MemoryDenyWriteExecute").Should().Be("yes");
        Value("RestrictAddressFamilies").Should().Be("AF_UNIX AF_INET AF_INET6");
    }

    [Fact]
    public void Outbound_network_is_denied_except_to_the_core_placeholder()
    {
        Value("IPAddressDeny").Should().Be("any");
        Value("IPAddressAllow").Should().NotBeNullOrWhiteSpace().And.NotBe("any");
    }

    [Fact]
    public async Task The_exec_start_arguments_are_accepted_by_the_program_and_not_rejected_as_usage()
    {
        var parts = Value("ExecStart").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        parts.Should().HaveCountGreaterThan(1);
        var error = new StringWriter();

        var code = await DomusMind.Node.Hosting.NodeHost.RunAsync(parts[1..], new StringWriter(), error, new CancellationToken(true));

        code.Should().NotBe(2, error.ToString());
        error.ToString().Should().NotContain("usage:");
    }

    [Fact]
    public void The_example_core_url_is_the_allowed_ip_literal_because_the_unit_cannot_resolve_names()
    {
        using var config = System.Text.Json.JsonDocument.Parse(File.ReadAllText(DeployPath("node.example.json")));
        var host = new Uri(config.RootElement.GetProperty("coreUrl").GetString()!).Host;

        System.Net.IPAddress.TryParse(host, out _).Should().BeTrue("IPAddressDeny=any also blocks the DNS resolver");
        Value("IPAddressAllow").Should().Be(host);
    }

    [Fact]
    public void The_program_runs_as_its_own_user_and_never_as_root()
    {
        Value("User").Should().Be("domusmind-node").And.NotBe("root");
        Directives(Unit()).Should().NotContain(d => d.Key == "AmbientCapabilities");
    }

    [Fact]
    public void The_unit_file_holds_no_environment_and_no_secret()
    {
        var text = Unit();

        Directives(text).Should().NotContain(d => d.Key == "Environment" || d.Key == "EnvironmentFile");
        SecretPattern().IsMatch(text).Should().BeFalse();
    }

    [Fact]
    public void The_polkit_template_lets_only_the_node_user_restart_listed_units_and_start_listed_recipes()
    {
        var rules = File.ReadAllText(DeployPath("50-domusmind-node.rules"));

        rules.Should().Contain("org.freedesktop.systemd1.manage-units")
            .And.Contain("subject.user !== \"domusmind-node\"")
            .And.Contain("verb === \"restart\"")
            .And.Contain("allowedUnits.indexOf(unit) !== -1")
            .And.Contain("polkit.Result.NO");
        rules.Should().Contain("verb === \"start\" && recipe !== null && allowedRecipes.indexOf(recipe[2]) !== -1");
        rules.Split("polkit.Result.YES").Should().HaveCount(3, "each of the two allows is conditional on its list");
    }

    [Theory]
    [InlineData("plan", "read-only")]
    [InlineData("apply", "yes")]
    public void A_recipe_unit_is_never_root_and_its_file_system_is_read_only_until_a_drop_in_opens_it(string operation, string home)
    {
        var unit = Directives(File.ReadAllText(DeployPath($"recipes/domusmind-recipe-{operation}@.service"))).Where(d => d.Section == "Service").ToArray();

        unit.Should().Contain(("Service", "User", "domusmind-recipe")).And.Contain(("Service", "NoNewPrivileges", "yes"))
            .And.Contain(("Service", "ProtectSystem", "strict")).And.Contain(("Service", "ProtectHome", home))
            .And.Contain(("Service", "CapabilityBoundingSet", "")).And.Contain(("Service", "TimeoutStartSec", "15min"));
        unit.Should().NotContain(d => d.Key == "ReadWritePaths");
        unit.Single(d => d.Key == "ExecStart").Value.Should().StartWith($"/etc/domusmind-recipes/%i/run {operation}");
    }

    [Fact]
    public void The_example_policy_is_a_valid_policy_with_synthetic_names()
    {
        var state = PolicyLoader.Load(DeployPath("policy.example.json"));

        state.Policy.Should().NotBeNull();
        state.Policy!.Actions.Should().ContainSingle(a => a.Id == "restart-service");
        state.Policy.Readings.Select(r => r.Id).Should().Contain(["service-state", "uptime", "disk", "memory", "load"]);
    }

    [Fact]
    public void The_example_config_is_json_with_placeholders_and_no_secret()
    {
        var text = File.ReadAllText(DeployPath("node.example.json"));

        new Uri(System.Text.Json.JsonDocument.Parse(text).RootElement.GetProperty("coreUrl").GetString()!).Host.Should().StartWith("192.0.2.", "a documentation address (RFC 5737)");
        SecretPattern().IsMatch(text).Should().BeFalse();
    }

    [GeneratedRegex(@"(password|passwd|secret|token|apikey|api_key|BEGIN [A-Z ]*PRIVATE KEY)\s*[=:]\s*\S", RegexOptions.IgnoreCase)]
    private static partial Regex SecretPattern();
}
