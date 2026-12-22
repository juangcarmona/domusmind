using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DomusMind.Api.Auth;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true)]
public sealed class ValidateBffAntiForgeryTokenAttribute : Attribute, IAsyncAuthorizationFilter, IOrderedFilter
{
    // Match the framework antiforgery filter's order after authentication and authorization.
    public int Order => 1000;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        if (!BffRequestBoundary.RequiresToken(http.Request)) return;

        var services = http.RequestServices;
        var configuration = services.GetRequiredService<IConfiguration>();
        var environment = services.GetRequiredService<IHostEnvironment>();
        if (!BffAuthenticationExtensions.IsEnabled(environment, configuration)) return;

        if (!BffRequestBoundary.HasExpectedOrigin(http, configuration) ||
            !await services.GetRequiredService<IAntiforgery>().IsRequestValidAsync(http))
        {
            context.Result = new ObjectResult(BffRequestBoundary.CsrfError(http))
            {
                StatusCode = StatusCodes.Status403Forbidden,
            };
        }
    }
}
