using DomusMind.Contracts.Chats;
using DomusMind.Modules.Chats.Contracts;

namespace DomusMind.Modules.Chats;

internal static class AssistantProviderRouteMapping
{
    public static AssistantProviderRouteResponse Map(AssistantProviderRoute route, bool canManage) =>
        new(route.FamilyId, canManage, route.IsDeploymentDefault, route.Targets.Select(x =>
            new AssistantProviderTargetResponse(x.Id, x.Name, x.Hosting, x.Protocol,
                x.Endpoint, x.Model, !string.IsNullOrEmpty(x.ApiKey))).ToArray());
}
