using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>Saves a trigger for a supported job. It is disabled and holds no grant: enabling, reading the source and publishing are separate decisions (UC-MANAGE-WORK-TRIGGER).</summary>
internal static class CreateTrigger
{
    public const int MaxRecordIdLength = 128;

    public static void MapEndpoint(RouteGroupBuilder group) =>
        group.MapPost("/", async (NewTrigger body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(body.Job, body.SourceModule, body.SourceRecordId, body.AtLocal, body.TimeZoneId), cancellationToken))
                    .ToHttp(view => Results.Created($"/api/platform/triggers/{view.Id}", view)))
            .Produces<TriggerView>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Command(string Job, string SourceModule, string SourceRecordId, string AtLocal, string TimeZoneId) : ICommand<CallResult<TriggerView>>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
        {
            var schedule = ScheduleValidation.Check(instance.AtLocal, instance.TimeZoneId);
            var errors = schedule.IsValid ? [] : schedule.Errors.ToList();
            if (!TriggerJobs.IsSupported(instance.Job ?? string.Empty, instance.SourceModule ?? string.Empty)) errors.Add("trigger.job_unsupported");
            if (string.IsNullOrWhiteSpace(instance.SourceRecordId) || instance.SourceRecordId.Length > MaxRecordIdLength) errors.Add("trigger.source_record_invalid");
            return Task.FromResult(errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]));
        }
    }

    internal sealed class Handler(ITriggerCallers callers, PlatformDbContext db, TimeProvider clock) : ICommandHandler<Command, CallResult<TriggerView>>
    {
        public async Task<CallResult<TriggerView>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (await callers.ResolveAsync(cancellationToken) is not { } caller) return CallResult<TriggerView>.Failed(CallStatus.Forbidden);

            TriggerTiming.TryParseAt(command.AtLocal, out var at);
            var now = clock.GetUtcNow();
            var trigger = new WorkTrigger
            {
                Id = TriggerId.New(), HouseholdId = caller.HouseholdId, Job = command.Job, SourceModule = command.SourceModule,
                SourceRecordId = command.SourceRecordId.Trim(), AtLocal = at, TimeZoneId = command.TimeZoneId, State = TriggerStates.Disabled,
                OwnerId = caller.UserId, CreatedBy = caller.UserId, CreatedAt = now, UpdatedAt = now,
            };
            db.WorkTriggers.Add(trigger);
            await db.SaveChangesAsync(cancellationToken);
            return CallResult<TriggerView>.Ok(TriggerView.From(trigger, now));
        }
    }
}

internal sealed record NewTrigger(string Job, string SourceModule, string SourceRecordId, string AtLocal, string TimeZoneId);
