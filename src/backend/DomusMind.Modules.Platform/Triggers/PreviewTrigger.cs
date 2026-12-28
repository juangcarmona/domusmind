using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Platform.Agents;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>Shows the next occurrences of a schedule and time zone. It reads the clock and nothing else: no occurrence, work item or model call (BR-TRIGGER-IS-NOT-PUBLICATION).</summary>
internal static class PreviewTrigger
{
    public static void MapEndpoint(RouteGroupBuilder group) =>
        group.MapPost("/preview", async (PreviewRequest body, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(body.AtLocal, body.TimeZoneId, body.Count), cancellationToken)).ToHttp(Results.Ok))
            .Produces<PreviewResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);

    internal sealed record Query(string AtLocal, string TimeZoneId, int? Count) : IQuery<CallResult<PreviewResponse>>;

    internal sealed class Validator : IValidator<Query>
    {
        public Task<ValidationResult> Validate(Query instance, CancellationToken cancellationToken) =>
            Task.FromResult(ScheduleValidation.Check(instance.AtLocal, instance.TimeZoneId));
    }

    internal sealed class Handler(TimeProvider clock, IOptions<TriggerOptions> options) : IQueryHandler<Query, CallResult<PreviewResponse>>
    {
        public Task<CallResult<PreviewResponse>> Handle(Query query, CancellationToken cancellationToken)
        {
            TriggerTiming.TryParseAt(query.AtLocal, out var at);
            TriggerTiming.TryZone(query.TimeZoneId, out var zone);
            var count = Math.Clamp(query.Count ?? 5, 1, options.Value.PreviewLimit);
            var slots = TriggerTiming.Next(at, zone, clock.GetUtcNow(), count)
                .Select(s => new PreviewOccurrence($"{s.LocalDate:yyyy-MM-dd}", s.Skipped is null ? s.DueAt : null, s.Skipped));
            return Task.FromResult(CallResult<PreviewResponse>.Ok(new PreviewResponse([.. slots])));
        }
    }
}

internal sealed record PreviewRequest(string AtLocal, string TimeZoneId, int? Count);

internal sealed record PreviewOccurrence(string LocalDate, DateTimeOffset? DueAt, string? Skipped);

internal sealed record PreviewResponse(IReadOnlyList<PreviewOccurrence> Occurrences);

/// <summary>The checks a schedule needs before it is previewed or saved. No time zone is inferred from the server.</summary>
internal static class ScheduleValidation
{
    public static ValidationResult Check(string? atLocal, string? timeZoneId)
    {
        var errors = new List<string>();
        if (!TriggerTiming.TryParseAt(atLocal, out _)) errors.Add("trigger.at_local_invalid");
        if (!TriggerTiming.TryZone(timeZoneId, out _)) errors.Add("trigger.time_zone_invalid");
        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]);
    }
}
