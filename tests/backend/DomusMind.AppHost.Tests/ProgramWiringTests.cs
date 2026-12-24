using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

namespace DomusMind.AppHost.Tests;

/// <summary>The development start (ADR-0017, ADR-0022, ADR-0028): every program is present, healthy-checked and wired to the right neighbours only.</summary>
public sealed class ProgramWiringTests
{
    private static readonly string[] Programs = ["api", "agents-host", "model-stub", "web-app"];

    [Fact]
    public async Task Every_program_and_the_database_server_is_in_the_model()
    {
        await using var model = await AppHostModel.BuildAsync();
        model.Resources.Select(r => r.Name).Should().Contain(["api", "agents-host", "model-stub", "web-app", "postgres"]);
    }

    [Fact]
    public async Task Every_program_has_a_health_check()
    {
        await using var model = await AppHostModel.BuildAsync();
        foreach (var name in Programs)
        {
            var resource = model.Resources.Single(r => r.Name == name);
            resource.Annotations.OfType<HealthCheckAnnotation>().Should().NotBeEmpty($"{name} must report Healthy to the dashboard");
        }
    }

    [Fact]
    public async Task The_agents_host_knows_only_the_core_and_its_own_database()
    {
        await using var model = await AppHostModel.BuildAsync();
        var host = model.Resources.OfType<DotnetProjectResource>().Single(r => r.Name == "agents-host");
        var environment = await model.EnvironmentAsync(host);

        environment.Should().ContainKey("ConnectionStrings__agents");
        environment["ConnectionStrings__agents"].Should().Contain("Username=domusmind_agents").And.Contain("Database=agents");
        environment.Should().ContainKeys("Core__BaseUrl", "Core__ClientId", "Core__ClientSecret");
        environment.Keys.Should().NotContain(k => k.Equals("ConnectionStrings__domusmind", StringComparison.OrdinalIgnoreCase),
            "the host must not see the core database (ADR-0022)");
        environment.Keys.Concat(environment.Values).Should().NotContain(v => v.Contains("model-stub", StringComparison.OrdinalIgnoreCase)
            || v.Contains("Models__", StringComparison.OrdinalIgnoreCase), "the model is the deployment's choice behind the core");
        host.Annotations.OfType<ResourceRelationshipAnnotation>().Select(r => r.Resource.Name)
            .Should().NotContain("model-stub").And.NotContain("domusmind");
    }

    [Fact]
    public async Task The_core_selects_the_stub_and_knows_the_host_credentials()
    {
        await using var model = await AppHostModel.BuildAsync();
        var api = model.Resources.OfType<DotnetProjectResource>().Single(r => r.Name == "api");
        var environment = await model.EnvironmentAsync(api);

        environment.Should().ContainKeys(
            "Agents__ClientId", "Agents__ClientSecret", "Agents__WorkTokenKey",
            "Models__Endpoints__0__Name", "Models__Endpoints__0__BaseUrl", "Models__Endpoints__0__ApiKey");
        environment["Models__Endpoints__0__IsStub"].Should().Be("true");
        environment["Models__Endpoints__0__Kind"].Should().Be("Local");
    }

    [Fact]
    public async Task Host_credentials_and_the_stub_key_are_secret_parameters_shared_by_both_sides()
    {
        await using var model = await AppHostModel.BuildAsync();
        var secrets = model.Resources.OfType<ParameterResource>().Where(p => p.Secret).Select(p => p.Name).ToList();
        secrets.Should().Contain(["agents-client-secret", "agents-work-token-key", "model-stub-api-key"]);

        var api = await model.EnvironmentAsync(model.Resources.OfType<DotnetProjectResource>().Single(r => r.Name == "api"));
        var host = await model.EnvironmentAsync(model.Resources.OfType<DotnetProjectResource>().Single(r => r.Name == "agents-host"));
        api["Agents__ClientSecret"].Should().Be("parameter:agents-client-secret").And.Be(host["Core__ClientSecret"]);
    }

    [Fact]
    public async Task The_stub_is_a_Development_program_that_receives_its_key_from_a_parameter()
    {
        await using var model = await AppHostModel.BuildAsync();
        var stub = model.Resources.OfType<DotnetProjectResource>().Single(r => r.Name == "model-stub");
        var environment = await model.EnvironmentAsync(stub);
        environment["Stub__ApiKey"].Should().Be("parameter:model-stub-api-key");
        environment["Telegram__Enabled"].Should().Be("false");
    }

    [Fact]
    public async Task The_work_token_key_is_long_enough_for_the_core_to_accept_it()
    {
        // The core refuses every agent call while the key is shorter than 32 characters (AgentHostOptions.MinimumKeyLength).
        await using var model = await AppHostModel.BuildAsync();
        var key = model.Resources.OfType<ParameterResource>().Single(p => p.Name == "agents-work-token-key");
        var value = await key.GetValueAsync(CancellationToken.None);
        value.Should().NotBeNull();
        value!.Length.Should().BeGreaterThanOrEqualTo(32);
    }
}
