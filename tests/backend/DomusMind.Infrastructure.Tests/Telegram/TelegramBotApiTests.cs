using System.Net;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramBotApiTests
{
    private const string Token = "9000000001:synthetic_fixture_token_1234567890";

    [Fact]
    public async Task UsesVerifiedNumericIdentityAndMinimumAdministratorStatus()
    {
        await using var fixture = new WireFixture("""
            {"ok":true,"result":{"status":"administrator","user":{"id":9000000001,"is_bot":true}}}
            """);
        var member = await fixture.Client.GetMemberAsync(-1001234567890, 9000000001, default);
        Assert.True(member.IsAdministrator);
        Assert.Equal(9000000001, member.UserId);
        Assert.Equal("api.telegram.org", fixture.Handler.Uri!.Host);
        Assert.Equal(HttpMethod.Post, fixture.Handler.Method);
    }

    [Theory]
    [InlineData("{\"ok\":true,\"result\":{\"id\":-1001234567890,\"type\":\"supergroup\",\"active_usernames\":{}}}")]
    [InlineData("{\"ok\":true,\"result\":{\"id\":-1001234567890,\"type\":\"supergroup\",\"is_forum\":\"false\"}}")]
    [InlineData("{\"ok\":true,\"result\":{}}")]
    public async Task UnsupportedWireResponsesBecomeRedactedUnavailable(string response)
    {
        await using var fixture = new WireFixture(response);
        var error = await Assert.ThrowsAsync<TelegramTransportUnavailableException>(
            () => fixture.Client.GetChatAsync(-1001234567890, default));
        Assert.Null(error.InnerException);
        Assert.DoesNotContain(Token, error.ToString());
    }

    [Theory]
    [InlineData("{\"ok\":true,\"result\":{\"id\":-1001234567890,\"type\":\"supergroup\",\"username\":\"public_group\"}}")]
    [InlineData("{\"ok\":true,\"result\":{\"id\":-1001234567890,\"type\":\"supergroup\",\"linked_chat_id\":-999}}")]
    [InlineData("{\"ok\":true,\"result\":{\"id\":-1001234567890,\"type\":\"channel\"}}")]
    public async Task PublicLinkedAndChannelDestinationsAreNotClosedGroups(string response)
    {
        await using var fixture = new WireFixture(response);
        Assert.False((await fixture.Client.GetChatAsync(-1001234567890, default)).IsClosedGroup);
    }

    [Fact]
    public async Task HttpFailureNeverRetainsTokenOrErrorBodyAndDoesNotRetry()
    {
        await using var fixture = new WireFixture("error with " + Token, HttpStatusCode.BadRequest);
        var error = await Assert.ThrowsAsync<TelegramTransportUnavailableException>(() => fixture.Client.GetMeAsync(default));
        Assert.Null(error.InnerException);
        Assert.DoesNotContain(Token, error.ToString());
        Assert.Equal(1, fixture.Handler.Calls);
    }

    [Fact]
    public async Task DisabledTransportNeverReadsSecretOrCallsNetwork()
    {
        var handler = new WireHandler("{}", HttpStatusCode.OK);
        using var http = new HttpClient(handler);
        var client = new TelegramBotApi(http, new StaticOptions(new() { Enabled = false, BotTokenFile = "/missing/file" }));
        await Assert.ThrowsAsync<TelegramTransportUnavailableException>(() => client.GetMeAsync(default));
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task PollingUsesOnlyExplicitAllowedUpdatesAndNeverDropsPendingWork()
    {
        await using var fixture = new WireFixture("{\"ok\":true,\"result\":[]}");
        Assert.Empty(await fixture.Client.PollAsync(123456, default));
        using var json = System.Text.Json.JsonDocument.Parse(fixture.Handler.Body!);
        Assert.Equal(123456, json.RootElement.GetProperty("offset").GetInt64());
        Assert.Equal(25, json.RootElement.GetProperty("timeout").GetInt32());
        Assert.Equal(100, json.RootElement.GetProperty("limit").GetInt32());
        Assert.Equal(new[] { "message", "my_chat_member", "chat_member" }, json.RootElement.GetProperty("allowed_updates")
            .EnumerateArray().Select(x => x.GetString()).ToArray());
        Assert.False(json.RootElement.TryGetProperty("drop_pending_updates", out _));
        Assert.EndsWith("/getUpdates", fixture.Handler.Uri!.AbsolutePath);
        Assert.Equal(1, fixture.Handler.Calls);
    }

    [Fact]
    public async Task ConflictIsClassifiedWithoutRetryTokenOrRemoteBody()
    {
        await using var fixture = new WireFixture("private error " + Token, HttpStatusCode.Conflict);
        var error = await Assert.ThrowsAsync<TelegramConsumerConflictException>(() => fixture.Client.PollAsync(0, default));
        Assert.Null(error.InnerException); Assert.DoesNotContain(Token, error.ToString());
        Assert.Equal(1, fixture.Handler.Calls);
    }

    private sealed class WireFixture : IAsyncDisposable
    {
        private readonly string _file = Path.GetTempFileName();
        private readonly HttpClient _http;
        public WireHandler Handler { get; }
        public TelegramBotApi Client { get; }
        public WireFixture(string response, HttpStatusCode status = HttpStatusCode.OK)
        {
            File.WriteAllText(_file, Token);
            Handler = new WireHandler(response, status); _http = new(Handler);
            Client = new(_http, new StaticOptions(new() { Enabled = true, BotTokenFile = _file }));
        }
        public ValueTask DisposeAsync() { _http.Dispose(); File.Delete(_file); return ValueTask.CompletedTask; }
    }
    private sealed class StaticOptions(TelegramOptions value) : IOptionsMonitor<TelegramOptions>
    {
        public TelegramOptions CurrentValue => value;
        public TelegramOptions Get(string? name) => value;
        public IDisposable? OnChange(Action<TelegramOptions, string?> listener) => null;
    }
    private sealed class WireHandler(string response, HttpStatusCode status) : HttpMessageHandler
    {
        public Uri? Uri { get; private set; }
        public HttpMethod? Method { get; private set; }
        public int Calls { get; private set; }
        public string? Body { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++; Uri = request.RequestUri; Method = request.Method;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            return new HttpResponseMessage(status) { Content = new StringContent(response) };
        }
    }
}
