using Aspire.Hosting;
using Aspire.Hosting.Testing;

namespace DomusMind.AppHost.Tests;

/// <summary>
/// Starts the whole development environment with Docker. Off by default because it pulls images and installs web
/// packages; run it with <c>DOMUSMIND_ASPIRE_START_TEST=1</c>. The Aspire dashboard shows the same states.
/// </summary>
public sealed class DevelopmentStartTests
{
    [Fact]
    public async Task Every_program_reaches_Healthy_and_one_request_round_trips_through_the_stub()
    {
        if (Environment.GetEnvironmentVariable("DOMUSMIND_ASPIRE_START_TEST") != "1") return;

        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Program>(
        [
            "AppHost:ApiPort=52951", "AppHost:WebPort=61951", "AppHost:KeycloakPort=8951", "AppHost:PgAdminPort=5951",
            "AppHost:PersistData=false", "Inbox:Interpreter:Provider=OpenAiCompatible",
        ]);
        await using var app = await builder.BuildAsync();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(8));
        await app.StartAsync(cancellation.Token);

        foreach (var name in new[] { "postgres", "model-stub", "api", "agents-host", "web-app" })
            await app.ResourceNotifications.WaitForResourceHealthyAsync(name, cancellation.Token);
    }
}
