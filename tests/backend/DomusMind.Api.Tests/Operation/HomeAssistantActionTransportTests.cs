using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Operation;

public sealed class HomeAssistantActionTransportTests
{
    [Theory]
    [InlineData("light.study", HomeActionVerb.TurnOn, "/api/services/light/turn_on")]
    [InlineData("fan.study", HomeActionVerb.TurnOff, "/api/services/fan/turn_off")]
    [InlineData("cover.study", HomeActionVerb.Open, "/api/services/cover/open_cover")]
    [InlineData("cover.study", HomeActionVerb.Close, "/api/services/cover/close_cover")]
    [InlineData("lock.study", HomeActionVerb.Lock, "/api/services/lock/lock")]
    [InlineData("lock.study", HomeActionVerb.Unlock, "/api/services/lock/unlock")]
    public async Task Maps_one_accepted_verb_to_one_device_service(string entity, HomeActionVerb verb, string route)
    {
        using var tokens = new PrivateToken();
        var outgoing = new StateAndServiceHandler();
        var connection = Guid.NewGuid();
        var transport = Transport(tokens, connection, outgoing);

        var answer = await transport.SendAsync(connection, entity, verb, CancellationToken.None);

        Assert.Equal(HomeSendResult.Accepted, answer);
        Assert.Equal(1, outgoing.Sends);
        Assert.Equal(route, outgoing.ActionPath);
        Assert.Equal(entity, outgoing.ActionEntity);
    }

    [Theory]
    [InlineData("automation.garage", HomeActionVerb.TurnOn)]
    [InlineData("cover.garage", HomeActionVerb.TurnOn)]
    [InlineData("lock.front_door", HomeActionVerb.Open)]
    [InlineData("light.unknown/path", HomeActionVerb.TurnOn)]
    public async Task Unsupported_targets_have_no_transport_fallback(string entity, HomeActionVerb verb)
    {
        using var tokens = new PrivateToken();
        var outgoing = new StateAndServiceHandler();
        var connection = Guid.NewGuid();
        var transport = Transport(tokens, connection, outgoing);

        Assert.Null(transport.OperationFor(entity, verb));
        Assert.Equal(HomeSendResult.Rejected, await transport.SendAsync(connection, entity, verb, CancellationToken.None));
        Assert.Equal(0, outgoing.Sends);
    }

    [Fact]
    public async Task An_uncertain_provider_response_is_sanitized_and_the_call_is_never_retried()
    {
        using var tokens = new PrivateToken();
        var outgoing = new StateAndServiceHandler { ActionStatus = HttpStatusCode.InternalServerError };
        var connection = Guid.NewGuid();
        var transport = Transport(tokens, connection, outgoing);

        var error = await Assert.ThrowsAsync<HttpRequestException>(() =>
            transport.SendAsync(connection, HomeSeed.LivingRoomLight, HomeActionVerb.TurnOn, CancellationToken.None));

        Assert.Equal("Home Assistant did not confirm accepting the action.", error.Message);
        Assert.Null(error.InnerException);
        Assert.Equal(1, outgoing.Sends);
    }

    [Fact]
    public async Task Generic_service_grant_cannot_send_and_exactly_reviewed_action_requires_single_use_confirmation()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        using var tokens = new PrivateToken();
        var outgoing = new StateAndServiceHandler();
        var home = HomeSeed.Ready();
        var transport = Transport(tokens, home.Id, outgoing);
        var actions = new HomeActions(fixture.Fresh, transport, transport, new FakeMembers(), fixture.Time,
            Options.Create(new HomeActionOptions { ReportAttempts = 1 }), new TestHouseholdProposalAdmission());
        home.ObserveOperation("read-state", transport.RequiredDefinition, verified: true);
        home.ReviewOperation("read-state", transport.RequiredDefinition);
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();

        var asker = new HomeAsker(FakeMembers.FamilyId, FakeMembers.AdultUser, HomeChannel.WebChats);
        var request = new HomeActionRequest("Living room", "light", HomeActionVerb.TurnOn);
        var unreviewed = await actions.OfferAsync(asker, request, CancellationToken.None);
        Assert.Equal(HomeOfferStatus.NotAvailable, unreviewed.Status);
        Assert.Equal(0, outgoing.Sends);

        var operation = transport.OperationFor(HomeSeed.LivingRoomLight, request.Verb)!;
        home.ObserveOperation(operation.Key, operation.Definition!, verified: true);
        home.ReviewOperation(operation.Key, operation.Definition!);
        await fixture.Db.SaveChangesAsync();

        var offer = await actions.OfferAsync(asker, request, CancellationToken.None);
        Assert.Equal(HomeOfferStatus.Offered, offer.Status);
        Assert.Equal(0, outgoing.Sends);
        var wrongActor = asker with { UserId = FakeMembers.ManagerUser };
        var denied = await actions.ConfirmAsync(wrongActor, offer.Offer!.Code, CancellationToken.None);
        Assert.Equal(HomeConfirmStatus.NoSuchOffer, denied.Status);
        Assert.Equal(0, outgoing.Sends);

        var confirmed = await actions.ConfirmAsync(asker, offer.Offer.Code, CancellationToken.None);
        Assert.Equal(HomeConfirmStatus.Done, confirmed.Status);
        Assert.Equal(2, outgoing.Reads);
        Assert.Equal(1, outgoing.Sends);
        var retry = await actions.ConfirmAsync(asker, offer.Offer.Code, CancellationToken.None);
        Assert.Equal(HomeConfirmStatus.AlreadyUsed, retry.Status);
        Assert.Equal(1, outgoing.Sends);
    }

    [Fact]
    public async Task The_operator_preview_reports_only_advertised_supported_services_and_leaves_actions_unverified()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        using var tokens = new PrivateToken();
        var outgoing = new StateAndServiceHandler
        {
            CatalogueJson = """
                [{"domain":"light","services":{"turn_on":{"name":"private metadata"},"toggle":{}}},
                 {"domain":"lock","services":{"unlock":{}}},
                 {"domain":"automation","services":{"turn_on":{}}}]
                """,
        };
        var home = HomeSeed.Ready();
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();
        var revision = home.Revision;
        var transport = Transport(tokens, home.Id, outgoing);
        var handler = new PreviewHomeServices.Handler(new HomeOperatorChanges(fixture.Db), fixture.Db, transport);

        var answer = await handler.Handle(new PreviewHomeServices.Query(home.Id, revision), CancellationToken.None);

        Assert.True(answer.Available);
        Assert.Equal(["light.turn_on", "lock.unlock"], answer.Services);
        Assert.Equal(1, outgoing.ServicePreviews);
        Assert.Equal(0, outgoing.Sends);
        Assert.Equal(revision, home.Revision);
        Assert.DoesNotContain(home.Operations, operation => operation.Key.StartsWith("call-service:", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""[{"domain":"light","services":[]}]""")]
    public async Task The_service_preview_refuses_incomplete_catalogue_responses(string response)
    {
        using var tokens = new PrivateToken();
        var outgoing = new StateAndServiceHandler { CatalogueJson = response };
        var connection = Guid.NewGuid();
        var transport = Transport(tokens, connection, outgoing);

        var error = await Assert.ThrowsAsync<HttpRequestException>(() =>
            transport.ListCompatibleServicesAsync(connection, CancellationToken.None));

        Assert.Equal("Home Assistant catalogue could not be read.", error.Message);
        Assert.Equal(0, outgoing.Sends);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Discovery_binds_native_climate_inputs_and_forwards_only_the_exact_confirmed_entity(bool legacy)
    {
        using var tokens = new PrivateToken();
        var outgoing = new StateAndServiceHandler
        {
            Discovered = true,
            LegacyClimate = legacy,
            CatalogueJson = """
                [{"domain":"climate","services":{
                   "set_temperature":{"target":{"entity":[{"domain":["climate"],"supported_features":[1]}]},
                     "fields":{"temperature":{"selector":{"number":{"min":0,"max":250}}},
                               "hvac_mode":{"selector":MODE_SELECTOR}}},
                   "set_duration":{"target":{"entity":{"domain":"climate"}},
                     "fields":{"duration":{"required":true,"selector":{"number":{"min":1,"max":60}}}}},
                   "unbounded":{"target":{},"fields":{}},
                   "unsafe":{"target":{"entity":{"domain":["climate","lock"]}}}
                }},{"domain":"script","services":{"turn_on":{"target":{"entity":{"domain":"script"}}}}}]
                """.Replace("MODE_SELECTOR", legacy
                    ? """{"select":{"options":["off","cool","heat"],"custom_value":false,"multiple":false}}"""
                    : """{"state":{"hide_states":["unknown"]}}""", StringComparison.Ordinal),
        };
        var connection = Guid.NewGuid();
        var transport = Transport(tokens, connection, outgoing);
        var actions = await transport.DiscoverAsync(connection, "climate.living", CancellationToken.None);
        Assert.Equal(["climate.set_duration", "climate.set_temperature"], actions.Select(action => action.Operation));
        var climate = actions.Single(action => action.Operation == "climate.set_temperature");
        Assert.Equal(28, climate.Inputs["temperature"].Maximum);
        Assert.Equal(["heat", "off"], climate.Inputs["hvac_mode"].Choices);
        Assert.Equal("°C", climate.Unit);
        Assert.Equal(0, outgoing.Sends);

        var request = JsonSerializer.SerializeToElement(new { temperature = 30, hvac_mode = "heat" });
        Assert.Null(HomeActionArguments.Validate(climate, request, useMaximumIfLower: false));
        var arguments = HomeActionArguments.Validate(climate, request, useMaximumIfLower: true)!;
        var action = new HomePreparedAction("climate.living", climate.Operation, arguments, HomeActionArguments.Definition(climate), "Living room");
        Assert.Equal(HomeSendResult.Accepted, await transport.SendDiscoveredAsync(connection, action, CancellationToken.None));
        Assert.Equal("/api/services/climate/set_temperature", outgoing.ActionPath);
        Assert.Equal("climate.living", outgoing.ActionEntity);
        Assert.Equal(28, outgoing.ActionBody.GetProperty("temperature").GetDecimal());
        Assert.Equal("heat", outgoing.ActionBody.GetProperty("hvac_mode").GetString());
        var report = await transport.ReadDiscoveredResultAsync(connection, action, DateTimeOffset.UtcNow.AddMinutes(-1), CancellationToken.None);
        Assert.Contains("temperature=28", report?.Value);
        Assert.Equal(1, outgoing.Sends);

        var bad = JsonSerializer.SerializeToElement(new { entity_id = "lock.door", temperature = 28, hvac_mode = "heat" });
        Assert.Null(HomeActionArguments.Validate(climate, bad, useMaximumIfLower: false));
    }

    private static HomeAssistantReadTransport Transport(PrivateToken tokens, Guid connection, StateAndServiceHandler handler) =>
        new(handler, Options.Create(new HomeAssistantReadOptions
        {
            Connections = new Dictionary<string, HomeAssistantReadConnection>
            {
                [connection.ToString("D")] = new() { Endpoint = "https://synthetic.example.test", TokenFile = tokens.Path },
            },
        }));

    private sealed class StateAndServiceHandler : HttpMessageHandler, IHttpClientFactory
    {
        public bool Discovered { get; init; }
        public bool LegacyClimate { get; init; }
        public JsonElement ActionBody { get; private set; }
        public int Reads { get; private set; }
        public int ServicePreviews { get; private set; }
        public string? CatalogueJson { get; init; }
        public int Sends { get; private set; }
        public string? ActionPath { get; private set; }
        public string? ActionEntity { get; private set; }
        public HttpStatusCode ActionStatus { get; init; } = HttpStatusCode.OK;

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("synthetic-token", request.Headers.Authorization?.Parameter);
            if (request.Method == HttpMethod.Post)
            {
                Sends++;
                ActionPath = request.RequestUri!.AbsolutePath;
                Assert.True(request.Headers.ConnectionClose);
                var body = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken);
                ActionEntity = body.GetProperty("entity_id").GetString();
                ActionBody = body;
                if (!Discovered) Assert.Single(body.EnumerateObject());
                return new HttpResponseMessage(ActionStatus);
            }

            if (request.RequestUri!.AbsolutePath == "/api/services")
            {
                Assert.Equal(HttpMethod.Get, request.Method);
                ServicePreviews++;
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(CatalogueJson!) };
            }

            if (request.RequestUri.AbsolutePath == "/api/config")
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { unit_system = new { temperature = "°C" } }),
                };

            Reads++;
            var entity = request.RequestUri!.Segments[^1];
            if (Discovered)
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new
                    {
                        entity_id = entity, state = Sends == 0 ? "off" : "heat",
                        last_reported = DateTimeOffset.UtcNow,
                        attributes = new { supported_features = 1, min_temp = 7, max_temp = 28,
                            hvac_modes = new[] { "off", "heat" }, temperature_unit = LegacyClimate ? null : "°C", temperature = Sends == 0 ? 20 : 28 },
                    }),
                };
            var observed = Sends == 0 ? "2027-01-15T08:59:00Z" : "2027-01-15T09:00:00Z";
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { entity_id = entity, state = Sends == 0 ? "off" : "on", last_reported = observed }),
            };
        }
    }

    private sealed class PrivateToken : IDisposable
    {
        public string Path { get; } = System.IO.Path.GetTempFileName();

        public PrivateToken() => File.WriteAllText(Path, "synthetic-token");

        public void Dispose() => File.Delete(Path);
    }
}
