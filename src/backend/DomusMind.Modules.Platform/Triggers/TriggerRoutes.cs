using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>The only way to map a trigger route: the operator group under /api/platform/triggers.</summary>
internal static class TriggerRoutes
{
    public static RouteGroupBuilder MapTriggerRoutes(this IEndpointRouteBuilder routes) =>
        routes.MapGroup("/api/platform/triggers").RequireAuthorization(PlatformPolicies.Operator).WithTags("Work triggers");
}

/// <summary>What the operator sees of a trigger. The summarised version and household identifiers other than the owner are not shown.</summary>
internal sealed record TriggerView(
    Guid Id, string Job, string SourceModule, string SourceRecordId, string AtLocal, string TimeZoneId, string State,
    long Revision, Guid Owner, Guid? PreviousOwner, TriggerGrantsView Grants, DateTimeOffset? NextOccurrence)
{
    public static TriggerView From(WorkTrigger t, DateTimeOffset now) => new(
        t.Id.Value, t.Job, t.SourceModule, t.SourceRecordId, t.AtLocal.ToString("HH:mm"), t.TimeZoneId, t.State, t.Revision,
        t.OwnerId, t.PreviousOwnerId, new TriggerGrantsView(t.SourceGranted, t.ExecutionGranted, t.PublicationGranted),
        t.State == TriggerStates.Enabled && TriggerTiming.TryZone(t.TimeZoneId, out var zone)
            ? TriggerTiming.Next(t.AtLocal, zone, now, 1, t.WeeklyAtLocal).FirstOrDefault()?.DueAt
            : null);
}

internal sealed record TriggerGrantsView(bool Source, bool Execution, bool Publication);
