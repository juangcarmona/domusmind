using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Infrastructure.Integrations.Herd;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Tests.Integrations.Herd;

public sealed class HerdFamilySynthesisClientTests
{
    private static readonly Guid Household = Guid.Parse("a5bc9dbd-43e4-4d08-9e87-9d977d671d89");
    private static readonly Guid Audience = Guid.Parse("7ef42957-14d0-4298-a330-7d2ca3eb8e09");
    private static readonly DateOnly Day = new(2026, 12, 22);
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RegistrationIsOptIn()
    {
        using var services = new ServiceCollection()
            .AddHerdFamilySynthesis(new ConfigurationBuilder().Build()).BuildServiceProvider();
        Assert.Null(services.GetService<IHerdFamilySynthesisClient>());
    }

    [Fact]
    public async Task SendsExactAgendaScopeAndAcceptsOnlyAnAttributedCorrelatedSelection()
    {
        Guid? sentId = null;
        var client = Create(async request =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://127.0.0.1:17649/family/v1/synthesize", request.RequestUri!.AbsoluteUri);
            Assert.Null(request.Headers.Authorization);

            using var payload = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            var body = payload.RootElement;
            sentId = body.GetProperty("requestId").GetGuid();
            Assert.Equal("herd-family/1", body.GetProperty("protocol").GetString());
            Assert.Equal(Now, body.GetProperty("issuedAt").GetDateTimeOffset());
            Assert.Equal(Household, body.GetProperty("householdId").GetGuid());
            Assert.Equal(Audience, body.GetProperty("audienceId").GetGuid());
            Assert.Equal("agenda", body.GetProperty("operation").GetString());
            Assert.Equal("2026-12-22", body.GetProperty("date").GetString());
            Assert.Equal("Europe/Madrid", body.GetProperty("timeZone").GetString());
            Assert.Equal("¿Qué requiere salir?", body.GetProperty("question").GetString());
            Assert.Equal("09:00", body.GetProperty("rows")[0].GetProperty("time").GetString());
            Assert.False(body.GetProperty("rows")[0].TryGetProperty("parent", out _));
            return Json(Reply(sentId.Value, "Agenda · 2026-12-22 · Europe/Madrid\n• 09:00 · Visita"));
        });
        var result = Assert.IsType<HerdFamilySynthesisResult>(await client.SynthesizeAsync(Agenda()));
        Assert.Equal(sentId, result.RequestId);
        Assert.Equal("Herd · Shepherd", result.Producer);
        Assert.Equal("DomusMind", result.Source);
    }

    [Fact]
    public async Task ListsOmitsCivilDateAndZoneAndRetainsIncompleteSource()
    {
        var requestId = Guid.NewGuid();
        var client = Create(async request =>
        {
            using var payload = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            var body = payload.RootElement;
            Assert.Equal(requestId, body.GetProperty("requestId").GetGuid());
            Assert.False(body.TryGetProperty("date", out _));
            Assert.False(body.TryGetProperty("timeZone", out _));
            Assert.Equal("lists", body.GetProperty("operation").GetString());
            Assert.Equal("incomplete", body.GetProperty("status").GetString());
            var row = body.GetProperty("rows")[0];
            Assert.False(row.TryGetProperty("time", out _));
            Assert.False(row.GetProperty("checked").GetBoolean());
            return Json(Reply(requestId, "Listas compartidas\n• Compra: [ ] Leche\nLa fuente indica que la vista es parcial.")
                with { Status = "incomplete" });
        });
        var result = Assert.IsType<HerdFamilySynthesisResult>(await client.SynthesizeAsync(
            new(Household, Audience, HerdFamilyOperation.Lists, null, null, "¿Qué falta?", [new("Leche", Parent: "Compra", Checked: false)], true, requestId)));
        Assert.Equal("incomplete", result.Status);
    }

    [Theory]
    [InlineData("mismatch")]
    [InlineData("fabricated-row")]
    [InlineData("duplicate-row")]
    [InlineData("denied")]
    [InlineData("busy")]
    [InlineData("offline")]
    [InlineData("invalid-json")]
    public async Task FailsClosedWithOneAttempt(string failure)
    {
        var requests = 0;
        var requestId = Guid.NewGuid();
        var client = Create(_ =>
        {
            requests++;
            var result = Reply(requestId, "Agenda · 2026-12-22 · Europe/Madrid\n• 09:00 · Visita");
            return Task.FromResult(failure switch
            {
                "mismatch" => Json(result with { RequestId = Guid.NewGuid() }),
                "fabricated-row" => Json(result with { Text = result.Text + "\n• Evento ajeno" }),
                "duplicate-row" => Json(result with { Text = result.Text + "\n• 09:00 · Visita" }),
                "denied" => new HttpResponseMessage(HttpStatusCode.Forbidden),
                "busy" => new HttpResponseMessage(HttpStatusCode.TooManyRequests),
                "offline" => throw new HttpRequestException("Not reachable"),
                "invalid-json" => new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{invalid", System.Text.Encoding.UTF8, "application/json"),
                },
                _ => throw new InvalidOperationException(),
            });
        });
        Assert.Null(await client.SynthesizeAsync(Agenda() with { RequestId = requestId }));
        Assert.Equal(1, requests);
    }

    [Fact]
    public async Task EmptyInvalidOrOversizedEvidenceNeverStartsTheRequest()
    {
        var client = Create(_ => throw new InvalidOperationException("Request crossed the configured boundary."));
        Assert.Null(await client.SynthesizeAsync(Agenda() with { Rows = [] }));
        Assert.Null(await client.SynthesizeAsync(Agenda() with { AudienceId = Guid.Empty }));
        Assert.Null(await client.SynthesizeAsync(Agenda() with { Question = "Agenda\nOtra línea" }));
        Assert.Null(await client.SynthesizeAsync(Agenda() with { TimeZone = "unknown" }));
        Assert.Null(await client.SynthesizeAsync(Agenda() with
        {
            Rows = Enumerable.Repeat(new HerdFamilyEvidenceRow(new string('è', 200)), 20).ToArray(),
        }));
        Assert.Null(await Create(_ => throw new InvalidOperationException(), "http://127.0.0.1:17649/family/v1/synthesize")
            .SynthesizeAsync(Agenda()));
    }

    private static HerdFamilySynthesisInput Agenda() => new(Household, Audience, HerdFamilyOperation.Agenda,
        Day, "Europe/Madrid", "¿Qué requiere salir?", [new("Visita", new(9, 0)), new("Videollamada", new(16, 0))]);

    private static HerdFamilySynthesisResult Reply(Guid id, string text) => new("herd-family/1", id,
        "Herd · Shepherd", "DomusMind", "ok", Guid.NewGuid().ToString("N"), "fixture-model", text);

    private static HttpResponseMessage Json(HerdFamilySynthesisResult result) => new(HttpStatusCode.OK)
    {
        Content = JsonContent.Create(result),
    };

    private static HerdFamilySynthesisClient Create(Func<HttpRequestMessage, Task<HttpResponseMessage>> send,
        string endpoint = "https://127.0.0.1:17649/family/v1/synthesize") =>
        new(new Factory(send), Options.Create(new HerdFamilySynthesisOptions { Enabled = true, Endpoint = endpoint }),
            new FixedTimeProvider(), NullLogger<HerdFamilySynthesisClient>.Instance);

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Factory(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new Handler(send));
    }

    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            send(request);
    }
}
