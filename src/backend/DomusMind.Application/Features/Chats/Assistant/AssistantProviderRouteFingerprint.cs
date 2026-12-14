using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DomusMind.Application.Features.Chats.Assistant;

public static class AssistantProviderRouteFingerprint
{
    public static string Compute(AssistantProviderRoute route) => Convert.ToHexStringLower(SHA256.HashData(
        Encoding.UTF8.GetBytes(JsonSerializer.Serialize(route.Targets.Select(x => new
            { x.Id, x.Name, x.Hosting, x.Protocol, x.Endpoint, x.Model })))));
}
