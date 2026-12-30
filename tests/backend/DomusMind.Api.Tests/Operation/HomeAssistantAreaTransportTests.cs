using System.Net;
using System.Net.Security;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using DomusMind.Modules.Operation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Operation;

public sealed class HomeAssistantAreaTransportTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public async Task Uses_fixed_metadata_commands_over_tls_or_returns_a_redacted_error(bool invalidReply, bool redirect, bool climate)
    {
        const string token = "synthetic-token";
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(names.Build());
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddHours(1));
        var constructor = WebApplication.CreateSlimBuilder();
        constructor.WebHost.ConfigureKestrel(server => server.Listen(IPAddress.Loopback, 0, listen => listen.UseHttps(certificate)));
        await using var application = constructor.Build();
        application.UseWebSockets();
        application.MapGet("/api/config", () => Results.NotFound());
        application.MapGet("/api/states/climate.study", () => Results.Json(new
        {
            entity_id = "climate.study", state = "off", last_reported = DateTimeOffset.UtcNow,
            attributes = new { min_temp = 7, max_temp = 28, supported_features = 1, hvac_modes = new[] { "off", "heat" } },
        }));
        application.MapGet("/api/services", () => Results.Text("""
            [{"domain":"climate","services":{"set_temperature":{
                "target":{"entity":[{"domain":["climate"],"supported_features":[1]}]},
                "fields":{"temperature":{"selector":{"number":{"min":0,"max":250}}},
                          "hvac_mode":{"selector":{"select":{"options":["off","heat","cool"]}}}}}}}]
            """, "application/json"));
        var seen = new List<string>();
        var redirectTargetReached = false;
        application.MapGet("/wrong", () =>
        {
            redirectTargetReached = true;
            return Results.BadRequest();
        });
        application.MapGet("/api/websocket", async context =>
        {
            if (redirect)
            {
                context.Response.Redirect("/wrong");
                return;
            }

            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            await SendAsync(socket, """{"type":"auth_required"}""");
            var auth = await ReceiveAsync(socket);
            var expectedAuth = auth.GetProperty("type").GetString() == "auth" && auth.GetProperty("access_token").GetString() == token;
            await SendAsync(socket, expectedAuth ? """{"type":"auth_ok"}""" : """{"type":"auth_invalid"}""");
            if (!expectedAuth) return;
            var replies = climate ? new[] { """{"unit_system":{"temperature":"°C"},"location_name":"Do not disclose"}""" } : new[]
            {
                """[{"area_id":"study","name":"Study"}]""",
                """[{"id":"device","area_id":"study"}]""",
                """[{"entity_id":"sensor.temperature","device_id":"device","name":"Hidden metadata"}]""",
            };
            for (var index = 0; index < replies.Length; index++)
            {
                var message = await ReceiveAsync(socket);
                seen.Add(message.GetProperty("type").GetString()!);
                var id = message.GetProperty("id").GetInt32();
                var reply = invalidReply ? """{"type":"result","id":9,"success":false,"error":{"message":"private response"}}"""
                    : $$"""{"type":"result","id":{{id}},"success":true,"result":{{replies[index]}}}""";
                await SendAsync(socket, reply);
                if (invalidReply) return;
            }
        });
        await application.StartAsync();

        var tokenFile = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(tokenFile, token);
            var options = new HomeAssistantReadOptions();
            var id = Guid.NewGuid();
            options.Connections[id.ToString("D")] = new() { Endpoint = application.Urls.Single(), TokenFile = tokenFile };
            using var outgoing = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseProxy = false,
                SslOptions = new SslClientAuthenticationOptions
                {
                    RemoteCertificateValidationCallback = (_, peer, _, errors) =>
                        peer is not null && peer.GetCertHashString() == certificate.GetCertHashString() &&
                        (errors & ~SslPolicyErrors.RemoteCertificateChainErrors) == SslPolicyErrors.None,
                },
            };
            var transport = new HomeAssistantReadTransport(new TestClientFactory(outgoing), Options.Create(options));
            if (climate)
            {
                var result = await transport.DiscoverAsync(id, "climate.study", CancellationToken.None);
                var action = result.Should().ContainSingle().Which;
                action.Unit.Should().Be("°C");
                action.Inputs["temperature"].Maximum.Should().Be(28);
                action.Inputs["hvac_mode"].Choices.Should().Equal("heat", "off");
                seen.Should().Equal("get_config");
            }
            else if (invalidReply || redirect)
            {
                var act = () => transport.ListAreaAssignmentsAsync(id, new HashSet<string> { "sensor.temperature" }, includeLabels: false, CancellationToken.None);
                await act.Should().ThrowAsync<HttpRequestException>().WithMessage("Home Assistant areas could not be read.");
                redirectTargetReached.Should().BeFalse();
            }
            else
            {
                var result = await transport.ListAreaAssignmentsAsync(id, new HashSet<string> { "sensor.temperature" }, includeLabels: false, CancellationToken.None);
                result.Should().ContainKey("sensor.temperature").WhoseValue.Should().Be(new HomeAreaRegistryEntry("Study"));
                seen.Should().Equal("config/area_registry/list", "config/device_registry/list", "config/entity_registry/list");
            }
        }
        finally
        {
            File.Delete(tokenFile);
        }
    }

    private static Task SendAsync(WebSocket socket, string message) =>
        socket.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(message)), WebSocketMessageType.Text, true, CancellationToken.None);

    private static async Task<JsonElement> ReceiveAsync(WebSocket socket)
    {
        var buffer = new byte[4096];
        var frame = await socket.ReceiveAsync(buffer.AsMemory(), CancellationToken.None);
        using var document = JsonDocument.Parse(buffer.AsMemory(0, frame.Count));
        return document.RootElement.Clone();
    }

    private sealed class TestClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }
}
