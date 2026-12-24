using FluentAssertions;
using System.Net;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DomusMind.Infrastructure.Tests.Telegram;

/// <summary>
/// A development start must never reach Telegram, even when configuration enables it, unless the explicit
/// Telegram:AllowDevelopmentReceiver switch is set (production bot safety).
/// </summary>
public sealed class TelegramDevelopmentGuardTests : IDisposable
{
    private readonly string tokenFile = Path.Combine(Path.GetTempPath(), $"telegram-guard-{Guid.NewGuid():N}.token");

    public TelegramDevelopmentGuardTests() => File.WriteAllText(tokenFile, "123456:development-guard-test-token");

    public void Dispose() => File.Delete(tokenFile);

    [Fact]
    public async Task Workers_make_no_Telegram_call_in_Development_without_the_switch()
    {
        var handler = new CountingHandler();
        await using var provider = Build("Development", allowDevelopmentReceiver: null, handler);

        await RunWorkersAsync(provider);

        handler.Calls.Should().Be(0);
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<DomusMind.Application.Abstractions.Integrations.Telegram.ITelegramBotApi>()
            .Enabled.Should().BeFalse();
    }

    [Fact]
    public async Task Workers_make_no_Telegram_call_in_Development_when_the_switch_is_false()
    {
        var handler = new CountingHandler();
        await using var provider = Build("Development", allowDevelopmentReceiver: false, handler);

        await RunWorkersAsync(provider);

        handler.Calls.Should().Be(0);
    }

    [Fact]
    public async Task The_explicit_switch_lets_the_receiver_reach_Telegram_in_Development()
    {
        var handler = new CountingHandler();
        await using var provider = Build("Development", allowDevelopmentReceiver: true, handler);

        await RunWorkersAsync(provider);

        handler.Calls.Should().BeGreaterThan(0, "the positive control proves the test can see a call");
    }

    [Fact]
    public async Task Production_environment_is_not_affected_by_the_guard()
    {
        var handler = new CountingHandler();
        await using var provider = Build("Production", allowDevelopmentReceiver: null, handler);

        await RunWorkersAsync(provider);

        handler.Calls.Should().BeGreaterThan(0);
    }

    private ServiceProvider Build(string environment, bool? allowDevelopmentReceiver, CountingHandler handler)
    {
        var values = new Dictionary<string, string?>
        {
            ["Telegram:Enabled"] = "true",
            ["Telegram:BotTokenFile"] = tokenFile,
        };
        if (allowDevelopmentReceiver is { } allow) values["Telegram:AllowDevelopmentReceiver"] = allow ? "true" : "false";
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IHostEnvironment>(new FakeEnvironment(environment));
        TelegramInfrastructureRegistration.AddTelegramInfrastructure(services, configuration);
        services.AddHttpClient<TelegramBotApi>().ConfigurePrimaryHttpMessageHandler(() => handler);
        return services.BuildServiceProvider();
    }

    private static async Task RunWorkersAsync(ServiceProvider provider)
    {
        using var stop = new CancellationTokenSource();
        var workers = new BackgroundService[]
        {
            ActivatorUtilities.CreateInstance<TelegramIngressWorker>(provider),
            ActivatorUtilities.CreateInstance<TelegramAnswerWorker>(provider),
            ActivatorUtilities.CreateInstance<TelegramPublicationWorker>(provider),
        };
        foreach (var worker in workers) await worker.StartAsync(stop.Token);
        await Task.Delay(TimeSpan.FromMilliseconds(1500));
        await stop.CancelAsync();
        foreach (var worker in workers)
        {
            try { await worker.StopAsync(CancellationToken.None); } catch (OperationCanceledException) { }
        }
    }

    private sealed class CountingHandler : HttpMessageHandler
    {
        private int calls;
        public int Calls => Volatile.Read(ref calls);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref calls);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        }
    }

    private sealed class FakeEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "DomusMind.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
