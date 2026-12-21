using System.Diagnostics;
using OpenTelemetry;

namespace DomusMind.Api.Telemetry;

// Minimize data before any exporter, including the development dashboard.
// The receiving collector additionally sanitizes events and resource attributes.
internal sealed class TelemetryPrivacyProcessor : BaseProcessor<Activity>
{
    private static readonly HashSet<string> AllowedTags = new(StringComparer.Ordinal)
    {
        "http.request.method", "http.response.status_code", "http.route",
        "server.address", "server.port", "network.protocol.name", "network.protocol.version",
        "db.system.name", "db.operation.name", "error.type",
        "herd.execution.id", "herd.task.id", "herd.agent.id", "herd.attempt",
    };

    public override void OnEnd(Activity activity)
    {
        if (activity.Source.Name == "Npgsql")
            activity.DisplayName = "postgresql";
        else if (activity.Kind == ActivityKind.Server)
            activity.DisplayName = activity.GetTagItem("http.route") is string route
                ? $"HTTP {activity.GetTagItem("http.request.method") ?? "request"} {route}"
                : "HTTP request";
        else if (activity.Kind == ActivityKind.Client)
            activity.DisplayName = $"HTTP {activity.GetTagItem("http.request.method") ?? "request"}";

        foreach (var tag in activity.TagObjects.ToArray())
        {
            if (!AllowedTags.Contains(tag.Key))
                activity.SetTag(tag.Key, null);
        }

        activity.SetStatus(activity.Status);
    }
}
