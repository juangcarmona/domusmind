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

        if (context.Request.Path.StartsWithSegments("/api") &&
            !HttpMethods.IsGet(context.Request.Method) &&
            !HttpMethods.IsHead(context.Request.Method) &&
            !HttpMethods.IsOptions(context.Request.Method))
        {
            var origin = context.Request.Headers.Origin.ToString();
            var expectedOrigin = configuration?["Bff:Origin"]?.TrimEnd('/') ?? $"{context.Request.Scheme}://{context.Request.Host}";
            // MVC validates these tokens after the endpoint's explicit authentication scheme
            // has selected its principal (notably the invitation-only pending identity).
            var mvcValidation = context.GetEndpoint()?.Metadata
                .GetMetadata<Microsoft.AspNetCore.Mvc.ValidateAntiForgeryTokenAttribute>() is not null;
            if (!string.Equals(origin, expectedOrigin, StringComparison.OrdinalIgnoreCase) ||
                (!mvcValidation && !await antiforgery.IsRequestValidAsync(context)))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new
                {
                    code = "csrf_rejected",
                    message = "A valid same-origin request token is required.",
                    traceId = context.TraceIdentifier,
                });
                return;
            }
        }

        await _next(context);
    }
}
