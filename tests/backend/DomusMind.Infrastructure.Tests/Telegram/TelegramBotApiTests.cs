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
        Assert.Equal(new[] { "message", "callback_query", "my_chat_member", "chat_member" }, json.RootElement.GetProperty("allowed_updates")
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

    [Theory]
    [InlineData(200, "{\"ok\":true,\"result\":{\"message_id\":45,\"chat\":{\"id\":-1001234567890}}}", "Confirmed", false)]
    [InlineData(200, "{\"ok\":true,\"result\":{\"message_id\":45,\"chat\":{\"id\":-999}}}", "Uncertain", true)]
    [InlineData(200, "not-json", "Uncertain", false)]
    [InlineData(408, "private upstream body", "Uncertain", false)]
    [InlineData(500, "private upstream body", "Uncertain", false)]
    [InlineData(400, "{\"ok\":false,\"parameters\":{\"migrate_to_chat_id\":-999}}", "Rejected", true)]
    [InlineData(403, "private upstream body", "Rejected", true)]
    [InlineData(429, "{\"ok\":false,\"parameters\":{\"retry_after\":7}}", "Rejected", false)]
    public async Task SendOutcomeIsClassifiedWithoutAutomaticRetryOrRawErrorLeak(int status, string response, string outcome, bool pause)
    {
        await using var fixture = new WireFixture(response, (HttpStatusCode)status);
        var result = await fixture.Client.SendPlainAsync(-1001234567890, "Plain synthetic answer", 20, default);
        Assert.Equal(outcome, result.Outcome); Assert.Equal(pause, result.PausePairing); Assert.Equal(1, fixture.Handler.Calls);
        Assert.DoesNotContain("private upstream body", result.ToString()); Assert.DoesNotContain(Token, result.ToString());
        using var wire = System.Text.Json.JsonDocument.Parse(fixture.Handler.Body!);
        Assert.Equal("-1001234567890", wire.RootElement.GetProperty("chat_id").GetString());
        Assert.Equal("Plain synthetic answer", wire.RootElement.GetProperty("text").GetString());
        Assert.False(wire.RootElement.TryGetProperty("parse_mode", out _));
        Assert.True(wire.RootElement.GetProperty("link_preview_options").GetProperty("is_disabled").GetBoolean());
        Assert.Equal(20, wire.RootElement.GetProperty("reply_parameters").GetProperty("message_id").GetInt64());
        Assert.False(wire.RootElement.GetProperty("reply_parameters").GetProperty("allow_sending_without_reply").GetBoolean());
        if (status == 429) { Assert.True(result.Retryable); Assert.Equal(7, result.RetryAfterSeconds); }
    }

    [Theory]
    [InlineData(15, true, 2)]
    [InlineData(15, false, 1)]
    [InlineData(-15, true, 0)]
    public async Task Private_topic_creation_requires_a_positive_chat_and_bot_support(long chatId, bool supported, int calls)
    {
        await using var fixture = new WireFixture(System.Text.Json.JsonSerializer.Serialize(new
        {
            ok = true,
            result = new { id = 42, is_bot = true, username = "fixture_bot", has_topics_enabled = supported, message_thread_id = 8 },
        }));

        if (chatId > 0 && supported)
        {
            Assert.Equal(8, await fixture.Client.CreatePrivateTopicAsync(chatId, default));
            Assert.EndsWith("/createForumTopic", fixture.Handler.Uri!.AbsolutePath);
            using var body = System.Text.Json.JsonDocument.Parse(fixture.Handler.Body!);
            Assert.Equal("15", body.RootElement.GetProperty("chat_id").GetString());
        }
        else
            await Assert.ThrowsAsync<TelegramTransportUnavailableException>(() => fixture.Client.CreatePrivateTopicAsync(chatId, default));

        Assert.Equal(calls, fixture.Handler.Calls);
    }

    [Theory]
    [InlineData(8, "private", "Confirmed")]
    [InlineData(9, "private", "Uncertain")]
    [InlineData(8, "supergroup", "Uncertain")]
    public async Task Private_reply_is_bound_to_the_acknowledged_chat_and_thread(int replyThread, string replyType, string expected)
    {
        await using var send = new WireFixture(System.Text.Json.JsonSerializer.Serialize(new
        {
            ok = true,
            result = new { message_id = 45, message_thread_id = replyThread, chat = new { id = 15, type = replyType } },
        }));
        var result = await send.Client.SendPrivateTopicAsync(15, 8, 20, "Synthetic answer", default);
        Assert.Equal(expected, result.Outcome);
        Assert.Equal(1, send.Handler.Calls);
        using var wire = System.Text.Json.JsonDocument.Parse(send.Handler.Body!);
        Assert.Equal(8, wire.RootElement.GetProperty("message_thread_id").GetInt64());
        Assert.True(wire.RootElement.GetProperty("protect_content").GetBoolean());
        Assert.Equal(20, wire.RootElement.GetProperty("reply_parameters").GetProperty("message_id").GetInt64());
        Assert.False(wire.RootElement.GetProperty("reply_parameters").GetProperty("allow_sending_without_reply").GetBoolean());
    }

    [Fact]
    public async Task Interactive_question_replies_to_the_requester_with_selective_force_reply_and_bold()
    {
        const long chat = -1001234567890;
        await using var send = new WireFixture("""
            {"ok":true,"result":{"message_id":45,"chat":{"id":-1001234567890}}}
            """);
        var result = await send.Client.SendInteractiveAsync(chat, "¿A qué hora en Aldeaclara?", 20,
            null, [new(15, 7)], true, default);
        Assert.Equal("Confirmed", result.Outcome);
        using var wire = System.Text.Json.JsonDocument.Parse(send.Handler.Body!);
        var markup = wire.RootElement.GetProperty("reply_markup");
        Assert.True(markup.GetProperty("force_reply").GetBoolean());
        Assert.True(markup.GetProperty("selective").GetBoolean());
        Assert.Equal(20, wire.RootElement.GetProperty("reply_parameters").GetProperty("message_id").GetInt64());
        Assert.False(wire.RootElement.TryGetProperty("parse_mode", out _));
        var entity = wire.RootElement.GetProperty("entities")[0];
        Assert.Equal("bold", entity.GetProperty("type").GetString());
        Assert.Equal(15, entity.GetProperty("offset").GetInt32());
        Assert.Equal(7, entity.GetProperty("length").GetInt32());
    }

    [Fact]
    public async Task Native_buttons_and_retirement_use_Telegram_wire_shapes()
    {
        const long chat = -1001234567890;
        await using var send = new WireFixture("""
            {"ok":true,"result":{"message_id":45,"chat":{"id":-1001234567890}}}
            """);
        var result = await send.Client.SendWithButtonsAsync(chat, "¿Creo la lista?", 20,
            [new("Crear lista", CallbackData: "fa:00000000000000000000000000000001y"),
                new("Abrir lista", Url: "https://domusmind.fixture.invalid/lists/123")], default);
        Assert.Equal("Confirmed", result.Outcome);
        Assert.EndsWith("/sendMessage", send.Handler.Uri!.AbsolutePath);
        using var wire = System.Text.Json.JsonDocument.Parse(send.Handler.Body!);
        var buttons = wire.RootElement.GetProperty("reply_markup").GetProperty("inline_keyboard")[0];
        Assert.Equal("Crear lista", buttons[0].GetProperty("text").GetString());
        Assert.StartsWith("fa:", buttons[0].GetProperty("callback_data").GetString());
        Assert.False(buttons[0].TryGetProperty("url", out _));
        Assert.False(buttons[1].TryGetProperty("callback_data", out _));
        Assert.EndsWith("/lists/123", buttons[1].GetProperty("url").GetString());

        await using var control = new WireFixture("""{"ok":true,"result":true}""");
        await control.Client.AnswerCallbackAsync("synthetic-query", default);
        Assert.EndsWith("/answerCallbackQuery", control.Handler.Uri!.AbsolutePath);
        using var acknowledgement = System.Text.Json.JsonDocument.Parse(control.Handler.Body!);
        Assert.Equal("synthetic-query", acknowledgement.RootElement.GetProperty("callback_query_id").GetString());
        await control.Client.RemoveButtonsAsync(chat, 45, default);
        Assert.EndsWith("/editMessageReplyMarkup", control.Handler.Uri!.AbsolutePath);
        using var edit = System.Text.Json.JsonDocument.Parse(control.Handler.Body!);
        Assert.Equal(45, edit.RootElement.GetProperty("message_id").GetInt64());
        Assert.Equal(0, edit.RootElement.GetProperty("reply_markup").GetProperty("inline_keyboard").GetArrayLength());
        Assert.Equal(2, control.Handler.Calls);
    }

    [Fact]
    public async Task OversizedOrWrongDestinationSendIsRejectedBeforeNetwork()
    {
        await using var fixture = new WireFixture("{}");
        Assert.Equal("Rejected", (await fixture.Client.SendPlainAsync(-1001234567890, new string('x', 3501), null, default)).Outcome);
        Assert.Equal("Rejected", (await fixture.Client.SendPlainAsync(123, "text", null, default)).Outcome);
        Assert.Equal(0, fixture.Handler.Calls);
    }

    [Fact]
    public async Task AttachmentDownloadUsesTheFixedBotEndpointAndExpectedLength()
    {
        const string bytes = "%PDF-synthetic-transport";
        await using var fixture = new WireFixture(
            FileResponse("documents/synthetic.pdf", bytes.Length),
            documentBytes: bytes);
        await using var result = await fixture.Client.OpenAsync(9000000001, "synthetic_pdf", bytes.Length, default);
        using var content = new StreamReader(result.Content);
        Assert.Equal(bytes, await content.ReadToEndAsync());
        Assert.Equal(2, fixture.Handler.Calls);
        Assert.Equal("api.telegram.org", fixture.Handler.Uri!.Host);
        Assert.Equal($"/file/bot{Token}/documents/synthetic.pdf", fixture.Handler.Uri.AbsolutePath);
        Assert.Equal(HttpMethod.Get, fixture.Handler.Method);
    }

    [Theory]
    [InlineData("documents/../synthetic.pdf", 20)]
    [InlineData("/documents/synthetic.pdf", 20)]
    [InlineData("documents/synthetic.pdf", 19)]
    public async Task AttachmentDescriptorWithUntrustedPathOrLengthStopsBeforeDownload(string path, int reportedLength)
    {
        await using var fixture = new WireFixture(
            FileResponse(path, reportedLength),
            documentBytes: "file that must not be fetched");
        var error = await Assert.ThrowsAsync<TelegramTransportUnavailableException>(() =>
            fixture.Client.OpenAsync(9000000001, "synthetic_pdf", 20, default));
        Assert.DoesNotContain(Token, error.ToString());
        Assert.Equal(1, fixture.Handler.Calls);
        Assert.EndsWith("/getFile", fixture.Handler.Uri!.AbsolutePath);
    }

    [Fact]
    public async Task AttachmentDownloadRequiresTheOriginalBotBeforeRequestingFileMetadata()
    {
        await using var fixture = new WireFixture("{}", documentBytes: "synthetic fixture");
        await Assert.ThrowsAsync<TelegramTransportUnavailableException>(() =>
            fixture.Client.OpenAsync(9000000002, "synthetic_pdf", 20, default));
        Assert.Equal(0, fixture.Handler.Calls);
    }

    private static string FileResponse(string path, int length) =>
        System.Text.Json.JsonSerializer.Serialize(new { ok = true, result = new { file_path = path, file_size = length } });

    private sealed class WireFixture : IAsyncDisposable
    {
        private readonly string _file = Path.GetTempFileName();
        private readonly HttpClient _http;
        public WireHandler Handler { get; }
        public TelegramBotApi Client { get; }
        public WireFixture(string response, HttpStatusCode status = HttpStatusCode.OK, string? documentBytes = null)
        {
            File.WriteAllText(_file, Token);
            Handler = new WireHandler(response, status, documentBytes); _http = new(Handler);
            Client = new(_http, new StaticOptions(new() { Enabled = true, BotTokenFile = _file,
                DocumentImportEnabled = documentBytes is not null }));
        }
        public ValueTask DisposeAsync() { _http.Dispose(); File.Delete(_file); return ValueTask.CompletedTask; }
    }
    private sealed class StaticOptions(TelegramOptions value) : IOptionsMonitor<TelegramOptions>
    {
        public TelegramOptions CurrentValue => value;
        public TelegramOptions Get(string? name) => value;
        public IDisposable? OnChange(Action<TelegramOptions, string?> listener) => null;
    }
    private sealed class WireHandler(string response, HttpStatusCode status, string? documentBytes = null) : HttpMessageHandler
    {
        public Uri? Uri { get; private set; }
        public HttpMethod? Method { get; private set; }
        public int Calls { get; private set; }
        public string? Body { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++; Uri = request.RequestUri; Method = request.Method;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(Method == HttpMethod.Get && documentBytes is not null ? documentBytes : response),
            };
        }
    }
}
