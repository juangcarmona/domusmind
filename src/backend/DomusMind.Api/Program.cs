using DomusMind.Modules.HouseholdAssets;
using DomusMind.Api;
using DomusMind.Api.OpenApi;
using DomusMind.Application.DependencyInjection;
using DomusMind.Modules.Languages;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Documents;
using DomusMind.Modules.Inbox;
using DomusMind.Modules.Tasks;
using DomusMind.Modules.Family;
using DomusMind.Modules.MealPlanning;
using DomusMind.Modules.Lists;
using DomusMind.Modules.Responsibilities;
using DomusMind.Modules.Chats;
using DomusMind.Modules.Setup;
using DomusMind.Modules.ModelGateway;
using DomusMind.Modules.Knowledge;
using DomusMind.Modules.Platform;
using DomusMind.Modules.Removals;
using DomusMind.Modules.Operation;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.DependencyInjection;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Api.Telemetry;
using DomusMind.Api.Auth;
using DomusMind.Api.Mcp;
using DomusMind.Mcp.DependencyInjection;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using System.Net;

var builder = WebApplication.CreateBuilder(args);

var reverseProxySettings = builder.Configuration.GetSection("ReverseProxy");
var knownProxyAddresses = ParseList(reverseProxySettings["KnownProxies"])
    .Select(value => IPAddress.TryParse(value, out var address)
        ? address
        : throw new InvalidOperationException($"ReverseProxy:KnownProxies contains invalid IP address '{value}'."))
    .ToArray();
var knownProxyNetworks = ParseList(reverseProxySettings["KnownIPNetworks"])
    .Select(value => System.Net.IPNetwork.TryParse(value, out var network)
        ? network
        : throw new InvalidOperationException($"ReverseProxy:KnownIPNetworks contains invalid CIDR network '{value}'."))
    .ToArray();
var allowedForwardedHosts = ParseList(reverseProxySettings["AllowedHosts"]);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.KnownProxies.Clear();
    options.KnownIPNetworks.Clear();
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;
    options.ForwardLimit = 1;
    foreach (var address in knownProxyAddresses)
    {
        options.KnownProxies.Add(address);
    }

    foreach (var network in knownProxyNetworks)
    {
        options.KnownIPNetworks.Add(network);
    }

    foreach (var host in allowedForwardedHosts)
    {
        options.AllowedHosts.Add(host);
    }
});

var swaggerEnabled = builder.Configuration.GetValue<bool?>("Swagger:Enabled")
    ?? builder.Environment.IsDevelopment();

// Add the MVC filter services required by [ValidateAntiForgeryToken] on the
// first-party MCP approval endpoints; the application remains controller/API based.
builder.Services.AddControllersWithViews();
builder.Services.AddAntiforgery();
builder.Services.AddHealthChecks();
builder.Services.AddListsRealtime();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddDocumentsModule(builder.Configuration);
builder.Services.AddSetupModule(builder.Configuration);
builder.Services.AddLanguagesModule();
builder.Services.AddInboxInterpretation();
builder.Services.AddInboxHandlers();
builder.Services.AddInboxPersistence(builder.Configuration);
builder.Services.AddCalendarHandlers(builder.Configuration);
builder.Services.AddCalendarPersistence(builder.Configuration);
builder.Services.AddListsHandlers();
builder.Services.AddListsPersistence(builder.Configuration);
builder.Services.AddHouseholdAssetsModule();
builder.Services.AddTasksModule();
builder.Services.AddTasksPersistence(builder.Configuration);
builder.Services.AddFamilyModule();
builder.Services.AddFamilyPersistence(builder.Configuration);
builder.Services.AddMealPlanningHandlers();
builder.Services.AddMealPlanningPersistence(builder.Configuration);
builder.Services.AddResponsibilitiesHandlers();
builder.Services.AddResponsibilitiesPersistence(builder.Configuration);
builder.Services.AddChatsHandlers();
builder.Services.AddChatsPersistence(builder.Configuration);
builder.Services.AddLanguagesPersistence(builder.Configuration);
builder.Services.AddPlatformModule(builder.Configuration);
builder.Services.AddModelGatewayModule(builder.Configuration);
// ADR-0027: the removal ledger lives in its own database (ConnectionStrings:removals); Knowledge reconciles against it.
builder.Services.AddRemovalsModule(builder.Configuration);
builder.Services.AddKnowledgeModule(builder.Configuration);
builder.AddOperationModule();
if (builder.Environment.IsProduction() && builder.Configuration["Authentication:Mode"] != "oidc-bff")
    throw new InvalidOperationException("Production requires Authentication:Mode=oidc-bff; local-password authentication is unavailable.");
builder.Services.AddDomusMindAuthentication(builder.Configuration);
var developmentBff = BffAuthenticationExtensions.IsEnabled(builder.Environment, builder.Configuration);
if (developmentBff)
    builder.Services.AddBff(builder.Configuration, production: !builder.Environment.IsDevelopment());
builder.Services.AddDomusMindMcpOAuth(builder.Configuration, builder.Environment);
builder.Services.AddDomusMindAuthorization();
builder.Services.AddDomusMindOpenApi();
builder.Services.AddDomusMindMcp(builder.Configuration);
builder.AddApplicationTelemetry();

var app = builder.Build();

// Validate provider secrets before database migrations can modify existing token material.
CalendarModule.ValidateIntegrationOptions(app.Services);
app.Logger.LogInformation(
    "DomusMind version {Version} (commit {Commit}) starting",
    builder.Configuration["DOMUSMIND_VERSION"] ?? "unknown",
    builder.Configuration["DOMUSMIND_COMMIT"] ?? "unknown");

app.UseDomusMindExceptionHandler();

app.UseForwardedHeaders();
if (builder.Environment.IsProduction())
    app.UseMiddleware<ProductionOriginBoundary>();

if (!developmentBff)
    app.UseHttpsRedirection();
app.UseRateLimiter();

if (swaggerEnabled)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
if (developmentBff)
    app.UseMiddleware<BffRequestBoundary>();
app.UseAuthorization();
app.UseDomusMindMcpOAuthResourceAuthorization();
app.UseDomusMindMcpOriginValidation();

var webRootPath = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
if (Directory.Exists(webRootPath))
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

// Liveness for the development dashboard and the container runtime; reports no data.
app.MapHealthChecks("/health").AllowAnonymous();
app.MapDomusMindEndpoints(webRootPath);
app.MapSetupEndpoints();
app.MapLanguagesEndpoints();
app.MapDocumentsEndpoints();
app.MapInboxEndpoints();
app.MapListsEndpoints();
app.MapCalendarEndpoints();
app.MapHouseholdAssetsEndpoints();
app.MapTasksEndpoints();
app.MapFamilyEndpoints();
app.MapMealPlanningEndpoints();
app.MapResponsibilitiesEndpoints();
app.MapChatsEndpoints();
app.MapPlatformEndpoints();
app.MapModelGatewayEndpoints();
app.MapKnowledgeEndpoints();
app.MapOperationEndpoints();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
    await dbContext.Database.MigrateAsync();
}
// Module migrations run after the core migrations: the Languages move migration needs the core table first.
using (var scope = app.Services.CreateScope())
{
    var assets = scope.ServiceProvider.GetRequiredService<DomusMind.Modules.HouseholdAssets.Persistence.HouseholdAssetsDbContext>();
    await assets.Database.MigrateAsync();
}
await DomusMind.Modules.Documents.DocumentsModule.MigrateDocumentsAsync(app.Services, CancellationToken.None);
await LanguagesModule.MigrateLanguagesAsync(app.Services, CancellationToken.None);
await InboxModule.MigrateInboxAsync(app.Services, CancellationToken.None);
await TasksModule.MigrateTasksAsync(app.Services, CancellationToken.None);
await FamilyModule.MigrateFamilyAsync(app.Services, CancellationToken.None);
await MealPlanningModule.MigrateMealPlanningAsync(app.Services, CancellationToken.None);
await ListsModule.MigrateListsAsync(app.Services, CancellationToken.None);
await CalendarModule.MigrateCalendarAsync(app.Services, CancellationToken.None);
await ResponsibilitiesModule.MigrateResponsibilitiesAsync(app.Services, CancellationToken.None);
await ChatsModule.MigrateChatsAsync(app.Services, CancellationToken.None);
await SetupModule.MigrateSetupAsync(app.Services, CancellationToken.None);
await OperationModule.MigrateOperationAsync(app.Services, CancellationToken.None);
await PlatformModule.MigratePlatformAsync(app.Services, CancellationToken.None);
await ModelGatewayModule.MigrateModelGatewayAsync(app.Services, CancellationToken.None);
await RemovalsModule.MigrateRemovalsAsync(app.Services, CancellationToken.None);
await KnowledgeModule.MigrateKnowledgeAsync(app.Services, CancellationToken.None);
// Operator command (ADR-0027): `dotnet DomusMind.Api.dll --rebuild-knowledge-index` deletes the passages, applies the whole removal
// ledger again and exits; the owning modules then queue their current versions for indexing.
if (args.Contains("--rebuild-knowledge-index"))
{
    var rebuilt = await KnowledgeModule.RebuildIndexAsync(app.Services, CancellationToken.None);
    app.Logger.LogInformation("Knowledge index rebuild finished; ledger applied: {Applied}", rebuilt);
    return rebuilt ? 0 : 1;
}
if (!developmentBff)
    await AuthSeedService.SeedAdminAsync(app.Services, CancellationToken.None);
if (developmentBff && builder.Environment.IsDevelopment())
    await DevelopmentBffTestUserSeeder.SeedAsync(app.Services, app.Configuration, CancellationToken.None);
using (var scope = app.Services.CreateScope())
{
    await McpOAuthSeedService.SeedClientAsync(scope.ServiceProvider, CancellationToken.None);
}
await LanguagesModule.SeedLanguagesAsync(app.Services, CancellationToken.None);

app.Run();
return 0;

static string[] ParseList(string? values) => string.IsNullOrWhiteSpace(values)
    ? []
    : values.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
