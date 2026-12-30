using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Channels;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramShoppingLoopbackTests
{
    [TelegramPostgreSqlFact]
    public async Task OriginalReceiverAndBotWirePersistAndReadOneUncheckedItemAfterLostReceipt()
    {
        var model = new TelegramFixtureConversation();
        await using var mock = new ShoppingBotLoopback();
        await using var fixture = await TelegramDatabaseFixture.CreateAsync(mock.Bot, services =>
        {
            services.AddSingleton<ITelegramBotApi>(mock.Bot);
            services.AddSingleton<ITelegramMessages>(mock.Bot);
            TelegramShoppingPostgreSqlTests.RegisterShopping(services);
            services.AddScoped<TelegramFamilyActionPlanning>();
            model.Register(services);
        });
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = limit.Token;
        await fixture.Pair();
        using var receiver = new TelegramIngressWorker(fixture.Services.GetRequiredService<IServiceScopeFactory>(),
            fixture.Clock, fixture.Process, NullLogger<TelegramIngressWorker>.Instance);
        await receiver.StartAsync(ct);
        try
        {
            await mock.ExpectOffset(0, ct);
            await mock.Push([], ct);
            await mock.ExpectOffset(0, ct);
            var challenge = await fixture.Send(new BeginTelegramIdentityCommand(fixture.FamilyId, fixture.ManagerId));
            await mock.Push([TelegramIngressPrivacyTests.Update(challenge.Instruction, updateId: 100,
                sent: fixture.Clock.Now.UtcDateTime)], ct);
            await mock.ExpectOffset(101, ct);
            var binding = await fixture.Send(new ConfirmTelegramIdentityCommand(fixture.FamilyId, fixture.ManagerId, challenge.ChallengeId));
            Assert.Equal("Verified", (await fixture.Send(new AttestTelegramAudienceCommand(fixture.FamilyId, fixture.ManagerId, [binding.Id]))).State);

            await using var db = fixture.Open();
            var stream = await db.Set<TelegramStreamRecord>().AsNoTracking().SingleAsync(ct);
            var h = new TelegramAnswerHarness(fixture, stream);
            var scenario = new TelegramShoppingPostgreSqlTests.ShoppingScenario(h);
            await TelegramFamilyActionsPostgreSqlTests.SetConsent(fixture, true);
            var selected = await scenario.AddList("Compra semanal", "shopping");
            var read = await fixture.Query(new GetTelegramReadSettingsQuery(fixture.FamilyId, fixture.ManagerId));
            await fixture.Send(new CreateTelegramReadGrantCommand(fixture.FamilyId, fixture.ManagerId, new(["Lists"],
                true, [], "Europe/Madrid", 1, true, read.Disclosures.Revision, true)));

            model.OfferShopping(fixture, "add", "Compra semanal", [new { name = "leche" }]);
            var proposal = await SubmitAsync("@fixture_bot añade leche a la compra", 101);
            Assert.True(await h.Produce(proposal));
            await h.Deliver(proposal);
            var offer = Assert.Single(mock.Sends);
            Assert.Equal(TelegramDatabaseFixture.ChatId.ToString(), offer.GetProperty("chat_id").GetString());
            Assert.Equal(20, offer.GetProperty("reply_parameters").GetProperty("message_id").GetInt64());
            var data = offer.GetProperty("reply_markup").GetProperty("inline_keyboard")[0][0].GetProperty("callback_data").GetString();
            Assert.NotNull(data);
            Assert.Empty(await scenario.Items(selected));

            var confirmation = await SendUpdateAsync(JsonSerializer.SerializeToElement(new
            {
                update_id = 102,
                callback_query = new
                {
                    id = "synthetic-confirmation", data,
                    from = new { id = TelegramDatabaseFixture.HumanId, is_bot = false },
                    message = new
                    {
                        message_id = 7001, date = fixture.Clock.Now.ToUnixTimeSeconds(),
                        chat = new { id = TelegramDatabaseFixture.ChatId, type = "supergroup" },
                        from = new { id = TelegramDatabaseFixture.BotId, is_bot = true },
                    },
                },
            }), 102);
            Assert.True(await h.Produce(confirmation));
            mock.LoseNextSend = true;
            await h.Deliver(confirmation);
            await h.Deliver(confirmation);
            Assert.Equal("Uncertain", await scenario.State(confirmation));
            Assert.Equal(2, mock.Sends.Count);
            var item = Assert.Single(await scenario.Items(selected));
            Assert.Equal("leche", item.Name.Value);
            Assert.False(item.Checked);

            model.UseTool(fixture, DomusMind.Agents.Contracts.ToolNames.ReadShopping, new { });
            var readId = await SubmitAsync("@fixture_bot Synthetic read", 103);
            Assert.True(await h.Produce(readId));
            await h.Deliver(readId);
            Assert.Contains("leche", mock.Sends.Last().GetProperty("text").GetString());
            Assert.Equal(0, fixture.Assistant.Calls);

            Task<Guid> SubmitAsync(string text, int id) => SendUpdateAsync(scenario.Update(text, id), id);

            async Task<Guid> SendUpdateAsync(JsonElement update, int id)
            {
                await mock.Push([update], ct);
                await mock.ExpectOffset(id + 1, ct);
                return (await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleAsync(x => x.UpdateId == id, ct)).Id;
            }
        }
        finally
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await receiver.StopAsync(timeout.Token);
        }
    }

    private sealed class ShoppingBotLoopback : IAsyncDisposable
    {
        private readonly HttpListener listener = new();
        private readonly Channel<JsonElement[]> incoming = Channel.CreateUnbounded<JsonElement[]>();
        private readonly Channel<long> offsets = Channel.CreateUnbounded<long>();
        private readonly CancellationTokenSource stop = new();
        private readonly string tokenFile = Path.GetTempFileName();
        private readonly HttpClient client;
        private readonly Task run;
        private readonly ConcurrentBag<Task> responses = [];
        public ConcurrentQueue<JsonElement> Sends { get; } = new();
        public TelegramBotApi Bot { get; }
        public bool LoseNextSend { get; set; }

        public ShoppingBotLoopback()
        {
            var socket = new TcpListener(IPAddress.Loopback, 0);
            socket.Start();
            var port = ((IPEndPoint)socket.LocalEndpoint).Port;
            socket.Stop();
            var address = new Uri($"http://127.0.0.1:{port}/");
            listener.Prefixes.Add(address.AbsoluteUri);
            listener.Start();
            File.WriteAllText(tokenFile, "9000000001:synthetic_wire_bot_token_only");
            client = new HttpClient(new LoopbackOnlyHandler(address) { InnerHandler = new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false } });
            Bot = new TelegramBotApi(client, new FixedOptions(new() { Enabled = true, BotTokenFile = tokenFile }));
            run = ServeAsync();
        }

        public ValueTask Push(JsonElement[] updates, CancellationToken ct) => incoming.Writer.WriteAsync(updates, ct);

        public async Task ExpectOffset(long offset, CancellationToken ct) => Assert.Equal(offset, await offsets.Reader.ReadAsync(ct));

        private async Task ServeAsync()
        {
            while (!stop.IsCancellationRequested)
                responses.Add(RespondAsync(await listener.GetContextAsync().WaitAsync(stop.Token)));
        }

        private async Task RespondAsync(HttpListenerContext context)
        {
            var ct = stop.Token;
            using var body = await JsonDocument.ParseAsync(context.Request.InputStream, cancellationToken: ct);
            var input = body.RootElement;
            var method = context.Request.Url!.Segments.Last();
            try
            {
                object? result = method switch
                {
                    "getMe" => new { id = TelegramDatabaseFixture.BotId, is_bot = true, username = "fixture_bot" },
                    "getChat" => new { id = TelegramDatabaseFixture.ChatId, type = "supergroup", title = "Synthetic private group" },
                    "getChatMemberCount" => 2,
                    "getChatMember" => Member(input.GetProperty("user_id").GetInt64()),
                    "getWebhookInfo" => new { url = "" },
                    "getUpdates" => await PollAsync(input.GetProperty("offset").GetInt64(), ct),
                    "sendMessage" => Send(input),
                    "answerCallbackQuery" => true,
                    _ => throw new InvalidOperationException($"Unexpected synthetic Bot API method {method}"),
                };
                context.Response.StatusCode = result is null ? 503 : 200;
                await JsonSerializer.SerializeAsync(context.Response.OutputStream, new { ok = result is not null, result }, cancellationToken: ct);
            }
            finally { context.Response.Close(); }
        }

        private static object Member(long id) => new
        {
            user = new { id, is_bot = id == TelegramDatabaseFixture.BotId },
            status = id == TelegramDatabaseFixture.BotId ? "administrator" : "member",
        };

        private async Task<JsonElement[]> PollAsync(long offset, CancellationToken ct)
        {
            await offsets.Writer.WriteAsync(offset, ct);
            return await incoming.Reader.ReadAsync(ct);
        }

        private object? Send(JsonElement body)
        {
            Sends.Enqueue(body.Clone());
            if (LoseNextSend)
            {
                LoseNextSend = false;
                return null;
            }
            return new { message_id = 7000 + Sends.Count, chat = new { id = TelegramDatabaseFixture.ChatId } };
        }

        public async ValueTask DisposeAsync()
        {
            await stop.CancelAsync();
            listener.Close();
            try { await run; }
            catch (OperationCanceledException) { }
            catch (HttpListenerException) when (stop.IsCancellationRequested) { }
            try { await Task.WhenAll(responses); }
            catch (OperationCanceledException) { }
            client.Dispose();
            stop.Dispose();
            File.Delete(tokenFile);
        }

        private sealed class LoopbackOnlyHandler(Uri endpoint) : DelegatingHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            {
                var original = request.RequestUri!;
                Assert.Equal("api.telegram.org", original.Host);
                request.RequestUri = new Uri(endpoint, original.PathAndQuery);
                return base.SendAsync(request, ct);
            }
        }

        private sealed class FixedOptions(TelegramOptions settings) : IOptionsMonitor<TelegramOptions>
        {
            public TelegramOptions CurrentValue => settings;
            public TelegramOptions Get(string? name) => settings;
            public IDisposable? OnChange(Action<TelegramOptions, string?> listener) => null;
        }
    }
}
