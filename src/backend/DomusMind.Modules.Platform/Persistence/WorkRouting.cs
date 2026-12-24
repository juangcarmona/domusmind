namespace DomusMind.Modules.Platform.Persistence;

/// <summary>Routing values stored on a request (ADR-0028). The safe value is the default: nothing leaves the household unless it is decided.</summary>
internal static class WorkRouting
{
    public const string LocalOnly = "local_only";
    public const string HostedAllowed = "hosted_allowed";
}
