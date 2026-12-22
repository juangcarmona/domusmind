using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using DomusMind.Api.Controllers;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Infrastructure.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Controllers;

public sealed class TelegramIntegrationsControllerTests
{
    [Theory]
    [InlineData("GET", "")]
    [InlineData("GET", "/setup")]
    [InlineData("POST", "/pairing")]
    [InlineData("DELETE", "/pairing")]
    [InlineData("PUT", "/shopping-action")]
    [InlineData("PUT", "/document-answers")]
    [InlineData("PUT", "/audience")]
    [InlineData("POST", "/identity/challenge")]
    [InlineData("POST", "/identity/confirm")]
    [InlineData("DELETE", "/identity")]
    [InlineData("GET", "/jobs")]
    [InlineData("POST", "/jobs")]
    [InlineData("PUT", "/jobs/11111111-1111-1111-1111-111111111111")]
    [InlineData("POST", "/jobs/11111111-1111-1111-1111-111111111111/enable")]
    [InlineData("POST", "/jobs/11111111-1111-1111-1111-111111111111/pause")]
    [InlineData("DELETE", "/jobs/11111111-1111-1111-1111-111111111111")]
    [InlineData("GET", "/read-grant")]
    [InlineData("POST", "/read-grant")]
    [InlineData("DELETE", "/read-grant")]
    public async Task ManagementRequiresAnAuthenticatedApplicationUser(string method, string suffix)
    {
        await using var host = await TestHost.Start();
        using var request = new HttpRequestMessage(new HttpMethod(method), host.Path + suffix)
            { Content = JsonContent.Create(new { }) };
        using var response = await host.Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, host.Dispatcher.Calls);
    }

    [Fact]
    public async Task RouteAndAuthenticatedUserDetermineAuthorityAndIdsRemainDecimalStrings()
    {
        await using var host = await TestHost.Start();
        var user = Guid.NewGuid();
        host.Client.DefaultRequestHeaders.Add("X-Telegram-Test-User", user.ToString());
        using var created = await host.Client.PostAsJsonAsync(host.Path + "/pairing", new
            { chatId = "-9007199254740993", userId = Guid.NewGuid(), familyId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var command = Assert.IsType<PairTelegramGroupCommand>(host.Dispatcher.Last);
        Assert.Equal(user, command.UserId);
        Assert.Equal(host.FamilyId, command.FamilyId);
        Assert.Equal("-9007199254740993", command.ChatId);
        using var response = await host.Client.GetAsync(host.Path);
        var wire = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(wire);
        var pairing = json.RootElement.GetProperty("pairing");
        Assert.Equal(JsonValueKind.String, pairing.GetProperty("botId").ValueKind);
        Assert.Equal("9007199254740993", pairing.GetProperty("botId").GetString());
        Assert.Equal("-9007199254740993", pairing.GetProperty("chatId").GetString());
        Assert.DoesNotContain("botToken", wire, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("nonceHash", wire, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SenderObservationCannotBeManufacturedThroughHttp()
    {
        await using var host = await TestHost.Start();
        host.Client.DefaultRequestHeaders.Add("X-Telegram-Test-User", Guid.NewGuid().ToString());
        using var response = await host.Client.PostAsJsonAsync(host.Path + "/identity/observe",
            new { telegramUserId = "8000000001", nonce = "fabricated" });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, host.Dispatcher.Calls);
    }

    [Fact]
    public async Task ApplicationDenialBecomesForbiddenAndNumericJsonCannotReplaceStringId()
    {
        await using var host = await TestHost.Start();
        host.Client.DefaultRequestHeaders.Add("X-Telegram-Test-User", Guid.NewGuid().ToString());
        host.Dispatcher.Deny = true;
        using var denied = await host.Client.GetAsync(host.Path);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        var calls = host.Dispatcher.Calls;
        using var malformed = await host.Client.PostAsJsonAsync(host.Path + "/pairing", new { chatId = -1001234567890L });
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        Assert.Equal(calls, host.Dispatcher.Calls);
    }

    [Fact]
    public async Task ReadGrantUsesAuthenticatedActorAndCannotAcceptClientAssertedHouseholdAuthority()
    {
        await using var host = await TestHost.Start(); var user = Guid.NewGuid();
        host.Client.DefaultRequestHeaders.Add("X-Telegram-Test-User", user.ToString());
        using var response = await host.Client.PostAsJsonAsync(host.Path + "/read-grant", new
        {
            capabilities = new[] { "Agenda" }, allSharedResources = true, resourceIds = Array.Empty<Guid>(),
            readTimeZone = "Europe/Madrid", expiryDays = 1, allowInference = false,
            disclosureRevision = "synthetic-disclosure", acknowledgeExternalProcessing = true,
            userId = Guid.NewGuid(), familyId = Guid.NewGuid(), isManager = true,
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var command = Assert.IsType<CreateTelegramReadGrantCommand>(host.Dispatcher.Last);
        Assert.Equal(user, command.UserId); Assert.Equal(host.FamilyId, command.FamilyId);
        Assert.Equal("Europe/Madrid", command.Request.ReadTimeZone); Assert.False(command.Request.AllowInference);
        Assert.True(command.Request.AcknowledgeExternalProcessing);
    }

    [Fact]
    public async Task ShoppingConsentRequiresExplicitDecisionAndUsesAuthenticatedHousehold()
    {
        await using var host = await TestHost.Start();
        var user = Guid.NewGuid();
        var pairing = Guid.NewGuid();
        host.Client.DefaultRequestHeaders.Add("X-Telegram-Test-User", user.ToString());
        using var malformed = await host.Client.PutAsJsonAsync(host.Path + "/shopping-action",
            new { pairingId = pairing, pairingGeneration = 3, expectedRevision = 8 });
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        Assert.Equal(0, host.Dispatcher.Calls);
        using var response = await host.Client.PutAsJsonAsync(host.Path + "/shopping-action", new
        {
            pairingId = pairing, pairingGeneration = 3, expectedRevision = 8, enabled = true,
            userId = Guid.NewGuid(), familyId = Guid.NewGuid(), isManager = true,
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var command = Assert.IsType<SetTelegramShoppingConsentCommand>(host.Dispatcher.Last);
        Assert.Equal(user, command.UserId);
        Assert.Equal(host.FamilyId, command.FamilyId);
        Assert.Equal(new TelegramShoppingConsentRequest(pairing, 3, 8, true), command.Request);
    }

    [Fact]
    public async Task DocumentAnswerConsentRequiresAnExplicitDecisionFromTheAuthenticatedActor()
    {
        await using var host = await TestHost.Start();
        var user = Guid.NewGuid();
        var pairing = Guid.NewGuid();
        host.Client.DefaultRequestHeaders.Add("X-Telegram-Test-User", user.ToString());
        using var malformed = await host.Client.PutAsJsonAsync(host.Path + "/document-answers",
            new { pairingId = pairing, pairingGeneration = 3, expectedRevision = 8 });
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        Assert.Equal(0, host.Dispatcher.Calls);
        using var response = await host.Client.PutAsJsonAsync(host.Path + "/document-answers", new
        {
            pairingId = pairing, pairingGeneration = 3, expectedRevision = 8, enabled = false,
            userId = Guid.NewGuid(), familyId = Guid.NewGuid(), isManager = true,
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var command = Assert.IsType<SetTelegramDocumentAnswerConsentCommand>(host.Dispatcher.Last);
        Assert.Equal(user, command.UserId);
        Assert.Equal(host.FamilyId, command.FamilyId);
        Assert.Equal(new TelegramDocumentAnswerConsentRequest(pairing, 3, 8, false), command.Request);
    }

    [Fact]
    public async Task PublicationEnableUsesAuthenticatedActorAndCannotAcceptClientAssertedAuthority()
    {
        await using var host = await TestHost.Start(); var user = Guid.NewGuid(); var job = Guid.NewGuid();
        host.Client.DefaultRequestHeaders.Add("X-Telegram-Test-User", user.ToString());
        using var response = await host.Client.PostAsJsonAsync(host.Path + $"/jobs/{job}/enable", new
        { expectedRevision = 7, disclosureRevision = "synthetic", acknowledgeExternalProcessing = true,
            userId = Guid.NewGuid(), familyId = Guid.NewGuid(), isManager = true });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var command = Assert.IsType<EnableTelegramPublicationCommand>(host.Dispatcher.Last);
        Assert.Equal(user, command.UserId); Assert.Equal(host.FamilyId, command.FamilyId); Assert.Equal(job, command.JobId);
        Assert.Equal(7, command.Request.ExpectedRevision);
    }

    private sealed class TestHost(WebApplication app, HttpClient client, RecordingDispatcher dispatcher) : IAsyncDisposable
    {
        public Guid FamilyId { get; } = Guid.NewGuid();
        public string Path => $"/api/families/{FamilyId}/telegram";
        public HttpClient Client => client;
        public RecordingDispatcher Dispatcher => dispatcher;
        public static async Task<TestHost> Start()
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
            builder.WebHost.UseTestServer(); builder.Logging.ClearProviders();
            builder.Services.AddControllers().AddApplicationPart(typeof(TelegramIntegrationsController).Assembly);
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddAuthentication("fixture").AddScheme<AuthenticationSchemeOptions, FixtureAuthentication>("fixture", _ => { });
            builder.Services.AddAuthorization();
            builder.Services.AddScoped<ICurrentUser, CurrentUserAccessor>();
            var recorder = new RecordingDispatcher();
            builder.Services.AddSingleton<ICommandDispatcher>(recorder);
            builder.Services.AddSingleton<IQueryDispatcher>(recorder);
            var app = builder.Build(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
            await app.StartAsync();
            return new(app, app.GetTestClient(), recorder);
        }
        public async ValueTask DisposeAsync() { client.Dispose(); await app.DisposeAsync(); }
    }

    private sealed class RecordingDispatcher : ICommandDispatcher, IQueryDispatcher
    {
        public int Calls { get; private set; }
        public object? Last { get; private set; }
        public bool Deny { get; set; }
        public Task<T> Dispatch<T>(ICommand<T> command, CancellationToken ct = default)
        {
            Calls++; Last = command;
            if (Deny) throw new UnauthorizedAccessException();
            return Task.FromResult((T)(object)new TelegramMutationResult(Guid.NewGuid(), "Draft"));
        }
        public Task<T> Dispatch<T>(IQuery<T> query, CancellationToken ct = default)
        {
            Calls++; Last = query;
            if (Deny) throw new UnauthorizedAccessException();
            return Task.FromResult((T)(object)new TelegramIntegrationStatus(true, true,
                new(Guid.NewGuid(), "9007199254740993", "fixture_bot", "-9007199254740993",
                    "Private fixture", "Draft", null, 1), [], null));
        }
    }

    private sealed class FixtureAuthentication(IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger, UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Guid.TryParse(Request.Headers["X-Telegram-Test-User"], out var user))
                return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.ToString())], Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
