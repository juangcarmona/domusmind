using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Infrastructure.Integrations.Herd;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Tests.Integrations.Herd;

public sealed class HerdDocumentAnswersClientTests
{
    [Fact]
    public void DocumentFlagIsIndependentOfTheFamilySpecialist()
    {
        using var baseline = Services([]);
        Assert.Null(baseline.GetService<IHerdDocumentAnswersClient>());

        using var documents = Services(new Dictionary<string, string?> { ["HerdDocumentAnswers:Enabled"] = "true" });
        Assert.NotNull(documents.GetService<IHerdDocumentAnswersClient>());
        Assert.Null(documents.GetService<IHerdFamilySynthesisClient>());

        using var family = Services(new Dictionary<string, string?> { ["HerdFamily:Enabled"] = "true" });
        Assert.NotNull(family.GetService<IHerdFamilySynthesisClient>());
        Assert.Null(family.GetService<IHerdDocumentAnswersClient>());
    }

    [Theory]
    [InlineData("answered", false)]
    [InlineData("answered", true)]
    [InlineData("insufficient", false)]
    [InlineData("insufficient", true)]
    [InlineData("unsupported", false)]
    [InlineData("wrong-evidence", true)]
    [InlineData("wrong-request", true)]
    [InlineData("unavailable", false)]
    [InlineData("denied", true)]
    [InlineData("malformed", false)]
    [InlineData("oversized", false)]
    public async Task UsesThePinnedHerdFixtureAndRejectsInvalidOutput(string scenario, bool telegramGroup)
    {
        var fixture = Fixture(telegramGroup);
        var original = fixture["request"]!;
        var now = original["issuedAtUtc"]!.GetValue<DateTimeOffset>();
        var requests = 0;
        var client = Client(now, async request =>
        {
            requests++;
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal(fixture["endpoint"]!.GetValue<string>(), request.RequestUri!.AbsolutePath);
            Assert.Null(request.Headers.Authorization);

            var actual = JsonNode.Parse(await request.Content!.ReadAsStringAsync())!;
            var expected = original.DeepClone();
            var sentId = actual["requestId"]!.GetValue<Guid>();
            expected["requestId"] = sentId;
            Assert.True(JsonNode.DeepEquals(expected, actual), actual.ToJsonString());

            if (scenario == "unavailable") return Json(HttpStatusCode.ServiceUnavailable, fixture["unavailable"]!.ToJsonString());
            if (scenario == "denied") return new HttpResponseMessage(HttpStatusCode.Forbidden);
            if (scenario == "malformed") return Json(HttpStatusCode.OK, "{");
            if (scenario == "oversized") return Json(HttpStatusCode.OK, new string('x', 20_000));
            var reply = fixture[scenario == "insufficient" ? "insufficient" : "answered"]!.DeepClone();
            reply["requestId"] = scenario == "wrong-request" ? Guid.NewGuid() : sentId;
            if (scenario == "unsupported") reply["quotes"]![0]!["text"] = "La hora es 19:45";
            if (scenario == "wrong-evidence") reply["quotes"]![0]!["evidenceId"] = "another-request";
            return Json(HttpStatusCode.OK, reply.ToJsonString());
        });

        var result = await client.AnswerAsync(Input(original) with
        {
            AudienceKind = telegramGroup ? HerdDocumentAudienceKind.TelegramGroup : HerdDocumentAudienceKind.Personal,
        }, CancellationToken.None);
        Assert.Equal(1, requests);
        if (scenario is not ("answered" or "insufficient"))
        {
            Assert.Null(result);
            return;
        }

        Assert.NotNull(result);
        var expectedReply = fixture[scenario]!;
        Assert.Equal(expectedReply["status"]!.GetValue<string>(), result.Status);
        Assert.Equal(expectedReply["model"]!.GetValue<string>(), result.Model);
        Assert.Equal(expectedReply["executionId"]!.GetValue<string>(), result.ExecutionId);
        if (scenario == "answered") Assert.Equal(expectedReply["quotes"]![0]!["text"]!.GetValue<string>(), Assert.Single(result.Quotes).Text);
        else Assert.Empty(result.Quotes);
    }

    [Fact]
    public async Task RejectsEmptyEvidenceAndWrongEndpointBeforeAnyNetworkCall()
    {
        var original = Fixture()["request"]!;
        var input = Input(original);
        Task<HttpResponseMessage> Unexpected(HttpRequestMessage _) => throw new InvalidOperationException("Unexpected network call");
        Assert.Null(await Client(DateTimeOffset.UtcNow, Unexpected).AnswerAsync(input with { Evidence = [] }, CancellationToken.None));
        Assert.Null(await Client(DateTimeOffset.UtcNow, Unexpected, "https://127.0.0.1:17649/family/v1/synthesize")
            .AnswerAsync(input, CancellationToken.None));
        Assert.Null(await Client(DateTimeOffset.UtcNow, Unexpected).AnswerAsync(input with { Question = new string('á', 1025) }, CancellationToken.None));
    }

    private static JsonNode Fixture(bool telegramGroup = false)
    {
        var name = telegramGroup ? "herd-document-answers-telegram-group-v1.json" : "herd-document-answers-v1.json";
        return JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Integrations", "Herd", "Fixtures", name)))!;
    }

    private static HerdDocumentAnswerInput Input(JsonNode request) => new(request["householdId"]!.GetValue<Guid>(),
        request["audience"]!["id"]!.GetValue<Guid>(), request["question"]!.GetValue<string>(), request["locale"]!.GetValue<string>(),
        request["evidence"]!.Deserialize<HerdDocumentEvidence[]>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!);

    private static ServiceProvider Services(IEnumerable<KeyValuePair<string, string?>> settings) =>
        new ServiceCollection().AddLogging()
            .AddHerdDocumentAnswers(new ConfigurationBuilder().AddInMemoryCollection(settings).Build())
            .AddHerdFamilySynthesis(new ConfigurationBuilder().AddInMemoryCollection(settings).Build())
            .BuildServiceProvider();

    private static HttpResponseMessage Json(HttpStatusCode status, string body) => new(status)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json"),
    };

    private static HerdDocumentAnswersClient Client(DateTimeOffset now, Func<HttpRequestMessage, Task<HttpResponseMessage>> send,
        string endpoint = "https://127.0.0.1:17650/family/v1/document-answers") =>
        new(new Factory(send), Options.Create(new HerdDocumentAnswersOptions { Enabled = true, Endpoint = endpoint }),
            new FixedTimeProvider(now), NullLogger<HerdDocumentAnswersClient>.Instance);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class Factory(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new Handler(send));
    }

    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }
}
