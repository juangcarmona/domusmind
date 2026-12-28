using System.Collections.Concurrent;
using DomusMind.Modules.Chats;
using DomusMind.Infrastructure.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DomusMind.Infrastructure.Tests.Chats;

public sealed class AssistantHttpLoggingTests
{
    [Theory]
    [InlineData(nameof(OllamaChatAssistant))]
    [InlineData(nameof(OpenAiCompatibleChatAssistant))]
    public async Task ActualNamedProviderClientDoesNotLogPathsOrContextOnTransportFailure(string name)
    {
        var capture = new Capture(); var services = new ServiceCollection();
        services.AddLogging(x => x.SetMinimumLevel(LogLevel.Trace).AddProvider(capture));
        services.AddChatsHandlers();
        services.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["ConnectionStrings:domusmind"] = "Host=127.0.0.1;Database=synthetic;Username=synthetic" }).Build());
        services.AddHttpClient(name).ConfigurePrimaryHttpMessageHandler(() => new Failure());
        services.AddHttpClient("ControlCapture").ConfigurePrimaryHttpMessageHandler(() => new Failure());
        await using var provider = services.BuildServiceProvider(); var factory = provider.GetRequiredService<IHttpClientFactory>();
        using (var client = factory.CreateClient(name))
        using (var body = new StringContent("SYNTHETIC-CONTEXT-SENTINEL"))
            await Assert.ThrowsAsync<HttpRequestException>(() => client.PostAsync("https://fixture.invalid/SYNTHETIC-PATH-SENTINEL?credential=SYNTHETIC-QUERY-SENTINEL", body));
        Assert.DoesNotContain(capture.Messages, x => x.Contains("SYNTHETIC-"));
        using (var client = factory.CreateClient("ControlCapture"))
            await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync("https://fixture.invalid/CONTROL-PATH-SENTINEL"));
        Assert.Contains(capture.Messages, x => x.Contains("CONTROL-PATH-SENTINEL"));
    }
    private sealed class Failure : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            => Task.FromException<HttpResponseMessage>(new HttpRequestException("Synthetic transport failure."));
    }
    private sealed class Capture : ILoggerProvider
    {
        public ConcurrentQueue<string> Messages { get; } = new();
        public ILogger CreateLogger(string categoryName) => new Sink(Messages);
        public void Dispose() { }
        private sealed class Sink(ConcurrentQueue<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                => messages.Enqueue(formatter(state, exception));
        }
    }
}
