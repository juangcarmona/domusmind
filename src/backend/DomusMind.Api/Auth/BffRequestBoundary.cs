using Microsoft.AspNetCore.Antiforgery;

namespace DomusMind.Api.Auth;

public sealed class BffRequestBoundary
{
    private readonly RequestDelegate _next;

    public BffRequestBoundary(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery, IConfiguration? configuration = null)
    {
        var path = context.Request.Path.Value?.TrimEnd('/') ?? "";
        if (context.Request.Path.StartsWithSegments("/api/auth/login") ||
            context.Request.Path.StartsWithSegments("/api/auth/refresh") ||
            context.Request.Path.StartsWithSegments("/api/auth/logout") ||
            context.Request.Path.StartsWithSegments("/api/auth/change-password") ||
            (configuration?["Authentication:Mode"] == "oidc-bff" &&
             (path.EndsWith("/regenerate-password", StringComparison.OrdinalIgnoreCase) ||
              path.EndsWith("/provision-access", StringComparison.OrdinalIgnoreCase) ||
              path.EndsWith("/members/invite", StringComparison.OrdinalIgnoreCase) ||
              path.EndsWith("/link-account", StringComparison.OrdinalIgnoreCase))))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        if (context.Request.Path.StartsWithSegments("/api") && !IsAgentHostRoute(context.Request) && RequiresToken(context.Request))
        {
            // MVC validates these tokens after the endpoint's explicit authentication scheme
            // has selected its principal (notably the invitation-only pending identity).
            var endpoint = context.GetEndpoint();
            var mvcValidation = endpoint?.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.ValidateAntiForgeryTokenAttribute>() is not null
                || endpoint?.Metadata.GetMetadata<ValidateBffAntiForgeryTokenAttribute>() is not null;
            if (!HasExpectedOrigin(context, configuration) || (!mvcValidation && !await antiforgery.IsRequestValidAsync(context)))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(CsrfError(context));
                return;
            }
        }

        await _next(context);
    }

    // The agents host calls /api/agent/* with a client or work token, never a cookie, and the AgentHost scheme rejects a
    // web session there (ADR-0022), so a browser token and origin have nothing to protect.
    private static bool IsAgentHostRoute(HttpRequest request) => request.Path.StartsWithSegments("/api/agent");

    internal static bool RequiresToken(HttpRequest request) =>
        !HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method) && !HttpMethods.IsOptions(request.Method);

    internal static bool HasExpectedOrigin(HttpContext context, IConfiguration? configuration)
    {
        var expected = configuration?["Bff:Origin"]?.TrimEnd('/') ?? $"{context.Request.Scheme}://{context.Request.Host}";
        return string.Equals(context.Request.Headers.Origin.ToString(), expected, StringComparison.OrdinalIgnoreCase);
    }

    internal static object CsrfError(HttpContext context) => new
    {
        code = "csrf_rejected",
        message = "A valid same-origin request token is required.",
        traceId = context.TraceIdentifier,
    };
}
