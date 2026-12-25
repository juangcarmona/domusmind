using System.Net;

namespace DomusMind.Modules.Inbox.Interpretation;

internal static class InboxProviderStatus
{
    internal static bool IsRetryableStatus(HttpStatusCode status) =>
        (int)status is 408 or 429 || (int)status >= 500;

    internal static bool IsCapabilityRejection(HttpStatusCode status, string body) =>
        status == HttpStatusCode.BadRequest
        && (body.Contains("json_schema", StringComparison.OrdinalIgnoreCase)
            || body.Contains("response_format", StringComparison.OrdinalIgnoreCase)
            || body.Contains("structured output", StringComparison.OrdinalIgnoreCase));
}
