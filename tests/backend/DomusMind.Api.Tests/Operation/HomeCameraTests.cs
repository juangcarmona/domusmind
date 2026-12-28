using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Operation;

public sealed class HomeCameraTests
{
    private const string Camera = "camera.front";
    // A one-pixel fixture. No household image or deployed Home Assistant connection is used.
    private static readonly byte[] SyntheticImage = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZsAAAAASUVORK5CYII=");

    [Fact]
    public async Task An_old_opening_requires_current_disclosure_then_operator_review_and_verification()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        using var source = new ImageSource();
        var home = await OpenCameraAsync(fixture, disclosure: null);
        var transport = source.Transport(home.Id);
        var command = new ReadHomeCamera.Snapshot(FakeMembers.FamilyId, FakeMembers.AdultUser, home.Id, Camera);
        var read = new ReadHomeCamera.Handler(fixture.Db, new FakeMembers(), transport);

        await UnavailableAsync(() => read.Handle(command, default));
        source.Calls.Should().Be(0);
        await new OpenHome.Handler(fixture.Db, new FakeMembers(), fixture.Time).Handle(
            new OpenHome.Command(FakeMembers.FamilyId, FakeMembers.ManagerUser, home.Id, HomeDisclosure.Revision), default);
        await UnavailableAsync(() => read.Handle(command, default));

        var changes = new HomeOperatorChanges(fixture.Db);
        (await Assert.ThrowsAsync<OperationException>(() => new VerifyHomeCamera.Handler(changes, transport)
            .Handle(new VerifyHomeCamera.Command(home.Id, Camera, home.Revision), default))).Code.Should().Be(OperationCodes.ReviewDoesNotMatchDefinition);
        await new ReviewHomeCamera.Handler(changes).Handle(new ReviewHomeCamera.Command(home.Id, HomeCameraAccess.Definition, home.Revision), default);
        await UnavailableAsync(() => read.Handle(command, default));

        (await new VerifyHomeCamera.Handler(changes, transport)
            .Handle(new VerifyHomeCamera.Command(home.Id, Camera, home.Revision), default)).Verified.Should().BeTrue();
        var list = await read.Handle(new ReadHomeCamera.List(FakeMembers.FamilyId, FakeMembers.AdultUser), default);
        list.Should().ContainSingle(x => x.EntityId == Camera && x.ConnectionId == home.Id);

        var image = await read.Handle(command, default);
        image.ContentType.Should().Be("image/png");
        image.Content.Should().Equal(SyntheticImage);
        source.Calls.Should().Be(2);

        var unrelated = command with { User = FakeMembers.StrangerUser };
        await UnavailableAsync(() => read.Handle(unrelated, default));
        source.Calls.Should().Be(2);
    }

    [Fact]
    public async Task A_restriction_that_arrives_during_the_upstream_request_discards_the_bytes()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        using var source = new ImageSource();
        var home = await OpenCameraAsync(fixture, HomeDisclosure.Revision);
        home.ObserveOperation(HomeCameraAccess.Operation, HomeCameraAccess.Definition, verified: true);
        home.ReviewOperation(HomeCameraAccess.Operation, HomeCameraAccess.Definition);
        await fixture.Db.SaveChangesAsync();

        source.BeforeResponse = async () =>
        {
            await using var other = fixture.Fresh();
            var changed = await other.HomeAssistantConnections.Include(x => x.Entities).SingleAsync();
            changed.RestrictEntity(Camera, restricted: true);
            await other.SaveChangesAsync();
        };
        var read = new ReadHomeCamera.Handler(fixture.Db, new FakeMembers(), source.Transport(home.Id));
        await UnavailableAsync(() => read.Handle(new ReadHomeCamera.Snapshot(FakeMembers.FamilyId, FakeMembers.AdultUser, home.Id, Camera), default));
        source.Calls.Should().Be(1);
    }

    [Fact]
    public async Task Browser_capture_is_transient_and_work_tokens_are_never_admitted()
    {
        using var source = new ImageSource();
        var home = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "Home");
        home.SetConfigured(true);
        home.SetEnabled(true);
        home.AssignToFamily(FakeMembers.FamilyId);
        home.OpenToFamily(FakeMembers.FamilyId, FakeMembers.ManagerUser, DateTimeOffset.UtcNow, HomeDisclosure.Revision);
        home.ObserveEntity(Camera);
        home.ClassifyEntity(Camera, "Porch", "camera", securityDevice: true);
        home.ObserveOperation(HomeCameraAccess.Operation, HomeCameraAccess.Definition, verified: true);
        home.ReviewOperation(HomeCameraAccess.Operation, HomeCameraAccess.Definition);

        await using var host = await NodeEndpointHost.StartAsync(configure: services =>
        {
            services.AddAuthentication("CameraRequest")
                .AddPolicyScheme("CameraRequest", null, options => options.ForwardDefaultSelector = context =>
                    context.Request.Headers.ContainsKey(NodeEndpointHost.WorkHeader) ? NodeEndpointHost.WorkScheme : BrowserScheme)
                .AddScheme<AuthenticationSchemeOptions, BrowserAuth>(BrowserScheme, _ => { });
            services.AddSingleton<ICurrentUser, BrowserMember>();
            services.AddSingleton<IHomeMembers, FakeMembers>();
            services.AddSingleton<IHttpClientFactory>(source);
            services.Configure<HomeAssistantReadOptions>(options => source.AddConnection(options, home.Id));
        });
        await using var db = host.NewContext();
        db.HomeAssistantConnections.Add(home);
        await db.SaveChangesAsync();

        var endpoint = $"/api/families/{FakeMembers.FamilyId:D}/homes/{home.Id:D}/cameras/{Camera}/snapshot";
        using var work = host.WorkClient();
        using var refused = await work.PostAsync(endpoint, null);
        refused.StatusCode.Should().Be(HttpStatusCode.NotFound);
        source.Calls.Should().Be(0);

        using var browser = new HttpClient { BaseAddress = host.MainBase };
        using var anonymous = await browser.PostAsync(endpoint, null);
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        browser.DefaultRequestHeaders.Add(BrowserHeader, "test");
        using var shot = await browser.PostAsync(endpoint, null);
        shot.StatusCode.Should().Be(HttpStatusCode.OK);
        shot.Content.Headers.ContentType!.MediaType.Should().Be("image/png");
        shot.Headers.CacheControl!.NoStore.Should().BeTrue();
        shot.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        (await shot.Content.ReadAsByteArrayAsync()).Should().Equal(SyntheticImage);
        source.Calls.Should().Be(1);
    }

    [Fact]
    public async Task Active_content_and_oversized_images_are_rejected()
    {
        using var source = new ImageSource();
        var home = Guid.NewGuid();
        var transport = source.Transport(home);
        source.ContentType = "image/svg+xml";
        (await transport.ReadSnapshotAsync(home, Camera, default)).Should().BeNull();
        source.ContentType = "image/png";
        source.Bytes = new byte[HomeAssistantReadTransport.MaxCameraBytes + 1];
        SyntheticImage.CopyTo(source.Bytes, 0);
        (await transport.ReadSnapshotAsync(home, Camera, default)).Should().BeNull();
    }

    private static async Task<HomeAssistantConnection> OpenCameraAsync(OperationFixture fixture, string? disclosure)
    {
        var home = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "Home");
        home.SetConfigured(true);
        home.SetEnabled(true);
        home.AssignToFamily(FakeMembers.FamilyId);
        home.OpenToFamily(FakeMembers.FamilyId, FakeMembers.ManagerUser, fixture.Time.GetUtcNow(), disclosure);
        home.ObserveEntity(Camera);
        home.ClassifyEntity(Camera, "Porch", "camera", securityDevice: true);
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();
        return home;
    }

    private static async Task UnavailableAsync(Func<Task<HomeCameraImage>> action) =>
        (await Assert.ThrowsAsync<OperationException>(action)).Code.Should().Be(OperationCodes.HomeEntityNotFound);

    private const string BrowserScheme = "TestCameraBrowser";
    private const string BrowserHeader = "X-Test-Camera-Browser";

    private sealed class BrowserMember : ICurrentUser
    {
        public Guid? UserId => FakeMembers.AdultUser;
        public string? Email => null;
        public bool IsAuthenticated => true;
        public IReadOnlyCollection<string> Roles => [];
    }

    private sealed class BrowserAuth(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.ContainsKey(BrowserHeader)) return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, FakeMembers.AdultUser.ToString())], BrowserScheme);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), BrowserScheme)));
        }
    }

    private sealed class ImageSource : HttpMessageHandler, IHttpClientFactory
    {
        private readonly string token = Path.GetTempFileName();
        public int Calls { get; private set; }
        public string ContentType { get; set; } = "image/png";
        public byte[] Bytes { get; set; } = SyntheticImage;
        public Func<Task>? BeforeResponse { get; set; }

        public HomeAssistantReadTransport Transport(Guid home)
        {
            var options = new HomeAssistantReadOptions();
            AddConnection(options, home);
            return new HomeAssistantReadTransport(this, Options.Create(options));
        }

        public void AddConnection(HomeAssistantReadOptions options, Guid home)
        {
            File.WriteAllText(token, "synthetic-token");
            options.Connections[home.ToString("D")] = new HomeAssistantReadConnection
            {
                Endpoint = "https://camera.example.test",
                TokenFile = token,
            };
        }

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            request.RequestUri!.AbsoluteUri.Should().Be("https://camera.example.test/api/camera_proxy/" + Camera);
            request.Headers.Authorization!.Parameter.Should().Be("synthetic-token");
            if (BeforeResponse is { } before) await before();

            var content = new ByteArrayContent(Bytes);
            content.Headers.ContentType = new MediaTypeHeaderValue(ContentType);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) File.Delete(token);
            base.Dispose(disposing);
        }
    }
}
