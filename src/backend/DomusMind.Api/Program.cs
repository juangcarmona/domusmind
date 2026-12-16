using DomusMind.Api.OpenApi;
using DomusMind.Application.DependencyInjection;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.DependencyInjection;
using DomusMind.Infrastructure.Languages;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Infrastructure.Integrations.Calendar.Microsoft;
using DomusMind.Api.Realtime;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Api.Telemetry;
using DomusMind.Api.Auth;
using DomusMind.Api.Mcp;
using DomusMind.Mcp.DependencyInjection;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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
builder.Services.AddSingleton<ListChangeNotifier>();
builder.Services.AddSingleton<IListChangeNotifier>(sp => sp.GetRequiredService<ListChangeNotifier>());
builder.Services.AddSingleton<IListChangePublisher>(sp => sp.GetRequiredService<ListChangeNotifier>());
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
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
builder.AddDevelopmentTelemetry();

var app = builder.Build();

// Validate provider secrets before database migrations can modify existing token material.
_ = app.Services.GetRequiredService<IOptions<MicrosoftGraphOptions>>().Value;
app.Logger.LogInformation(
    "DomusMind version {Version} (commit {Commit}) starting",
    builder.Configuration["DOMUSMIND_VERSION"] ?? "unknown",
    builder.Configuration["DOMUSMIND_COMMIT"] ?? "unknown");

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exceptionFeature = context.Features.Get<IExceptionHandlerFeature>();
        var exception = exceptionFeature?.Error;
        var logger = context.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("GlobalExceptionHandler");

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        if (exception is DbUpdateConcurrencyException)
        {
            logger.LogInformation("Concurrent update rejected for a versioned resource");
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await context.Response.WriteAsJsonAsync(new
            {
                code = "concurrency_conflict",
                error = "This list changed in another session. Refresh and retry.",
                traceId = context.TraceIdentifier,
            });
            return;
        }

        if (exception is HandlerResolutionException resolutionException)
        {
            logger.LogError(
                resolutionException,
                "Dispatcher handler resolution failed for {HandlerType}",
                resolutionException.HandlerType);

            await context.Response.WriteAsJsonAsync(new
            {
                code = "handler_resolution_failed",
                message = "An internal handler registration is missing.",
                traceId = context.TraceIdentifier,
            });
            return;
        }

        logger.LogError(exception, "Unhandled server exception");
        await context.Response.WriteAsJsonAsync(new
        {
            code = "internal_server_error",
            message = "An unexpected error occurred.",
            traceId = context.TraceIdentifier,
        });
    });
});

app.UseForwardedHeaders();
if (builder.Environment.IsProduction())
{
    var origin = new Uri(builder.Configuration["Bff:Origin"]!);
    app.Use(async (context, next) =>
    {
        if (context.Request.Path == "/api/system/ping") { await next(context); return; }
        if (!context.Request.IsHttps || !string.Equals(context.Request.Host.Value, origin.Authority, StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status421MisdirectedRequest;
            return;
        }
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers["Referrer-Policy"] = "same-origin";
        context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow, noarchive";
        await next(context);
    });
}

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

app.MapDomusMindEndpoints(webRootPath);

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
    await dbContext.Database.MigrateAsync();
}
if (!developmentBff)
    await AuthSeedService.SeedAdminAsync(app.Services, CancellationToken.None);
if (developmentBff && builder.Environment.IsDevelopment())
    await DevelopmentBffTestUserSeeder.SeedAsync(app.Services, app.Configuration, CancellationToken.None);
using (var scope = app.Services.CreateScope())
{
    await McpOAuthSeedService.SeedClientAsync(scope.ServiceProvider, CancellationToken.None);
}
await LanguageSeedService.SeedAsync(app.Services, CancellationToken.None);

app.Run();

static string[] ParseList(string? values) => string.IsNullOrWhiteSpace(values)
    ? []
    : values.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
