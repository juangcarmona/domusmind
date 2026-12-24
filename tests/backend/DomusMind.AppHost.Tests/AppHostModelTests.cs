using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using Aspire.Hosting.Postgres;

namespace DomusMind.AppHost.Tests;

public sealed class AppHostModelTests
{
    [Fact]
    public async Task Model_is_not_empty()
    {
        await using var model = await AppHostModel.BuildAsync();
        var resources = model.Resources;
        resources.OfType<DotnetProjectResource>().Should().NotBeEmpty("scans that find nothing pass vacuously");
    }

    [Fact]
    public async Task Postgres_runs_the_pgvector_image()
    {
        await using var model = await AppHostModel.BuildAsync();
        var resources = model.Resources;
        var server = resources.OfType<PostgresServerResource>().Should().ContainSingle().Subject;
        var image = server.Annotations.OfType<ContainerImageAnnotation>().Single();
        image.Image.Should().Be("pgvector/pgvector");
        image.Tag.Should().Be("1.0.0-pg17", "the development image is pinned so the start is reproducible");
    }

    [Fact]
    public async Task Core_and_agents_databases_belong_to_the_server()
    {
        await using var model = await AppHostModel.BuildAsync();
        var resources = model.Resources;
        var databases = resources.OfType<PostgresDatabaseResource>().ToList();
        databases.Select(d => d.DatabaseName).Should().BeEquivalentTo("domusmind", "agents", "removals");
        databases.Should().OnlyContain(d => d.Parent.Name == "postgres");
    }

    [Fact]
    public async Task Core_reaches_the_removal_ledger_with_its_own_role_and_never_through_the_core_role()
    {
        await using var model = await AppHostModel.BuildAsync();
        var api = model.Resources.OfType<DotnetProjectResource>().Single(r => r.Name == "api");
        var environment = await model.EnvironmentAsync(api);

        environment.Should().ContainKey("ConnectionStrings__removals");
        environment["ConnectionStrings__removals"].Should().Contain("Username=domusmind_removals").And.Contain("Database=removals");
        environment["ConnectionStrings__removals"].Should().NotContain("domusmind_core");
    }

    [Fact]
    public async Task Every_credential_is_a_secret_parameter()
    {
        await using var model = await AppHostModel.BuildAsync();
        var resources = model.Resources;
        var parameters = resources.OfType<ParameterResource>().ToList();
        parameters.Select(p => p.Name).Should().Contain(
            ["domusmind-core-password", "domusmind-agents-password", "domusmind-removals-password"]);
        parameters.Where(p => p.Name.Contains("password", StringComparison.OrdinalIgnoreCase)
                || p.Name.Contains("secret", StringComparison.OrdinalIgnoreCase)
                || p.Name.Contains("key", StringComparison.OrdinalIgnoreCase))
            .Should().OnlyContain(p => p.Secret);
    }

    [Fact]
    public async Task Core_connects_with_its_own_role_not_the_superuser()
    {
        await using var model = await AppHostModel.BuildAsync();
        var resources = model.Resources;
        var api = resources.OfType<DotnetProjectResource>().Single(r => r.Name == "api");
        var environment = await model.EnvironmentAsync(api);
        environment.Should().ContainKey("ConnectionStrings__domusmind");
        environment["ConnectionStrings__domusmind"].Should().Contain("Username=domusmind_core").And.Contain("Database=domusmind");
        environment["ConnectionStrings__domusmind"].Should().NotContain("Username=postgres");
    }

    [Fact]
    public async Task Postgres_mounts_the_init_script_and_passes_role_passwords()
    {
        await using var model = await AppHostModel.BuildAsync();
        var resources = model.Resources;
        var server = resources.OfType<PostgresServerResource>().Single();
        var mounts = server.Annotations.OfType<ContainerMountAnnotation>().Select(m => m.Target).ToList();
        mounts.Should().Contain("/docker-entrypoint-initdb.d/10-init.sh").And.Contain("/dev-postgres/init.sql");
        var environment = await model.EnvironmentAsync(server);
        environment.Should().ContainKeys("DOMUSMIND_CORE_PASSWORD", "DOMUSMIND_AGENTS_PASSWORD");
    }
}
