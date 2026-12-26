using System.Net;
using System.Text;
using DomusMind.Modules.Operation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Operation;

public sealed class HomeAssistantReadTransportTests
{
    private static readonly Guid North = Guid.Parse("429a38a0-2305-440a-8b76-e04e35ca311f");
    private static readonly Guid South = Guid.Parse("680fbdec-933c-4c79-99a8-ec6aac443553");
    private const string Entity = "sensor.kitchen_temperature";

    [Fact]
    public async Task Reads_the_classified_entity_from_the_configured_home_with_its_source_and_timestamp()
    {
        using var tokens = new TokenFiles();
        var outgoing = new StateHandler();
        var transport = Transport(tokens, outgoing);
        var reading = await transport.ReadAsync(South, Entity, CancellationToken.None);

        Assert.Equal("https://south.example.test/api/states/sensor.kitchen_temperature", outgoing.RequestUri?.AbsoluteUri);
        Assert.Equal(HttpMethod.Get, outgoing.Method);
        Assert.Equal("Bearer", outgoing.Scheme);
        Assert.Equal("synthetic-south", outgoing.Token);
        Assert.Equal(new HomeObservation("21.3", "°C", Entity, new DateTimeOffset(2026, 12, 26, 8, 41, 0, TimeSpan.Zero)), reading);
    }

    [Fact]
    public async Task Unconfigured_homes_never_fall_back_to_another_connection()
    {
        using var tokens = new TokenFiles();
        var outgoing = new StateHandler();
        var transport = Transport(tokens, outgoing);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            transport.ReadAsync(Guid.NewGuid(), Entity, CancellationToken.None));
        Assert.Null(outgoing.RequestUri);
    }

    [Theory]
    [InlineData("sensor.other", "21")]
    [InlineData(Entity, "unavailable")]
    [InlineData(Entity, "unknown")]
    public async Task Refuses_unavailable_or_substituted_state(string entityId, string value)
    {
        using var tokens = new TokenFiles();
        var outgoing = new StateHandler(
            $$"""{"entity_id":"{{entityId}}","state":"{{value}}","last_updated":"2026-12-26T08:30:00Z"}""");
        Assert.Null(await Transport(tokens, outgoing).ReadAsync(North, Entity, CancellationToken.None));
    }

    [Theory]
    [InlineData("http://north.example.test")]
    [InlineData("https://user:pass@north.example.test")]
    [InlineData("https://north.example.test/path")]
    [InlineData("https://north.example.test?token=hidden")]
    public async Task Refuses_non_tls_addresses_and_urls_with_embedded_credentials_or_paths(string address)
    {
        using var tokens = new TokenFiles();
        var outgoing = new StateHandler();
        var transport = Transport(tokens, outgoing, address);

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => transport.ReadAsync(North, Entity, CancellationToken.None));
        Assert.DoesNotContain(address, error.Message);
        Assert.Null(outgoing.RequestUri);
    }

    [Theory]
    [InlineData("camera.front_door")]
    [InlineData("../config")]
    public async Task Never_calls_a_camera_or_a_non_entity_path(string entity)
    {
        using var tokens = new TokenFiles();
        var outgoing = new StateHandler();
        Assert.Null(await Transport(tokens, outgoing).ReadAsync(North, entity, CancellationToken.None));
        Assert.Null(outgoing.RequestUri);
    }

    [Fact]
    public async Task Malformed_payload_and_denied_requests_report_only_a_generic_transport_error()
    {
        using var tokens = new TokenFiles();
        var nonJson = new StateHandler("private-body");
        var denied = new StateHandler("private-body", HttpStatusCode.Forbidden);
        foreach (var outgoing in new[] { nonJson, denied })
        {
            var error = await Assert.ThrowsAsync<HttpRequestException>(() =>
                Transport(tokens, outgoing).ReadAsync(North, Entity, CancellationToken.None));
            Assert.Equal("Home Assistant state could not be read.", error.Message);
            Assert.Null(error.InnerException);
        }
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("[{\"attributes\":{\"friendly_name\":\"private-label\"}}]")]
    [InlineData("[{\"entity_id\":\"sensor.duplicate\"},{\"entity_id\":\"sensor.duplicate\"}]")]
    public async Task An_incomplete_catalogue_cannot_replace_the_last_discovery(string body)
    {
        using var tokens = new TokenFiles();
        var outgoing = new StateHandler(body);
        var error = await Assert.ThrowsAsync<HttpRequestException>(() => Transport(tokens, outgoing).DiscoverAsync(South, CancellationToken.None));
        Assert.Equal("Home Assistant catalogue could not be read.", error.Message);
        Assert.Null(error.InnerException);
        Assert.Equal("https://south.example.test/api/states", outgoing.RequestUri?.AbsoluteUri);
        Assert.Equal("synthetic-south", outgoing.Token);
    }

    [Fact]
    public async Task An_oversized_catalogue_is_rejected_without_returning_a_partial_result()
    {
        using var tokens = new TokenFiles();
        var body = "[]" + new string(' ', HomeAssistantReadTransport.MaxCatalogueBytes);
        var error = await Assert.ThrowsAsync<HttpRequestException>(() =>
            Transport(tokens, new StateHandler(body)).DiscoverAsync(North, CancellationToken.None));
        Assert.Equal("Home Assistant catalogue could not be read.", error.Message);
    }

    [Fact]
    public async Task Module_binds_the_connection_id_from_deployment_configuration()
    {
        using var tokens = new TokenFiles();
        var outgoing = new StateHandler();
        var entries = new Dictionary<string, string?>
        {
            [$"Operation:HomeAssistant:Connections:{South:D}:Endpoint"] = "https://south.example.test",
            [$"Operation:HomeAssistant:Connections:{South:D}:TokenFile"] = tokens.SouthPath,
        };
        var settings = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        var services = new ServiceCollection();
        services.AddOperationModule(settings);
        services.AddSingleton<IHttpClientFactory>(new StateClientFactory(outgoing));
        using var provider = services.BuildServiceProvider();

        var transport = provider.GetRequiredService<IHomeReadingAdapter>();
        var reading = await transport.ReadAsync(South, Entity, CancellationToken.None);

        Assert.Equal("21.3", reading?.Value);
        Assert.Equal("synthetic-south", outgoing.Token);
        Assert.Same(transport, provider.GetRequiredService<IHomeActionAdapter>());
    }

    private static HomeAssistantReadTransport Transport(TokenFiles tokens, StateHandler handler, string northEndpoint = "https://north.example.test") =>
        new(new StateClientFactory(handler), Options.Create(new HomeAssistantReadOptions
        {
            Connections = new Dictionary<string, HomeAssistantReadConnection>
            {
                [North.ToString("D")] = new() { Endpoint = northEndpoint, TokenFile = tokens.NorthPath },
                [South.ToString("D")] = new() { Endpoint = "https://south.example.test", TokenFile = tokens.SouthPath },
            },
        }));

    private sealed class StateClientFactory(StateHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class StateHandler(string body = """
        {"entity_id":"sensor.kitchen_temperature","state":"21.3","attributes":{"unit_of_measurement":"°C","private":"discard"},
        "last_reported":"2026-12-26T08:41:00Z","last_updated":"2026-12-26T08:30:00Z"}
        """, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }
        public HttpMethod? Method { get; private set; }
        public string? Scheme { get; private set; }
        public string? Token { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            Method = request.Method;
            Scheme = request.Headers.Authorization?.Scheme;
            Token = request.Headers.Authorization?.Parameter;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }

    private sealed class TokenFiles : IDisposable
    {
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("domusmind-home-assistant-test-");
        public string NorthPath => Path.Combine(directory.FullName, "north");
        public string SouthPath => Path.Combine(directory.FullName, "south");

        public TokenFiles()
        {
            File.WriteAllText(NorthPath, "synthetic-north");
            File.WriteAllText(SouthPath, "synthetic-south\n");
        }

        public void Dispose() => directory.Delete(recursive: true);
    }
}
