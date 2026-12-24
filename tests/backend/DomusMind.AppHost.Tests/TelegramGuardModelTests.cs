using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

namespace DomusMind.AppHost.Tests;

public sealed class TelegramGuardModelTests
{
    [Fact]
    public async Task Every_project_disables_Telegram_and_carries_no_other_Telegram_variable()
    {
        await using var model = await AppHostModel.BuildAsync();
        var resources = model.Resources;
        var projects = resources.OfType<DotnetProjectResource>().ToList();
        projects.Should().NotBeEmpty();
        foreach (var project in projects)
        {
            var environment = await model.EnvironmentAsync(project);
            environment.Should().Contain(new KeyValuePair<string, string>("Telegram__Enabled", "false"), project.Name);
            environment.Keys.Where(k => k.Contains("Telegram", StringComparison.OrdinalIgnoreCase))
                .Should().BeEquivalentTo(["Telegram__Enabled"], project.Name);
        }
    }

    [Fact]
    public async Task No_resource_is_a_tunnel_webhook_or_bot_parameter()
    {
        await using var model = await AppHostModel.BuildAsync();
        var resources = model.Resources;
        resources.Should().NotBeEmpty();
        resources.Select(r => r.GetType().Name).Should().NotContain(n => n.Contains("Tunnel", StringComparison.OrdinalIgnoreCase));
        resources.Select(r => r.Name).Should().NotContain(n =>
            n.Contains("telegram", StringComparison.OrdinalIgnoreCase)
            || n.Contains("webhook", StringComparison.OrdinalIgnoreCase)
            || n.Contains("tunnel", StringComparison.OrdinalIgnoreCase));
        foreach (var resource in resources.OfType<IResourceWithEnvironment>())
        {
            var environment = await model.EnvironmentAsync(resource);
            environment.Values.Should().NotContain(v => v.Contains("setWebhook", StringComparison.OrdinalIgnoreCase)
                || v.Contains("api.telegram.org", StringComparison.OrdinalIgnoreCase), resource.Name);
        }
    }
}
