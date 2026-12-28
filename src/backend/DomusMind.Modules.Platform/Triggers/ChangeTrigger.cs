using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>Changes when a trigger runs. It is disabled again and work authorised under the old definition is invalid (LC-WORK-TRIGGER CHANGE).</summary>
internal static class ChangeTrigger
{
    public static void MapEndpoint(RouteGroupBuilder group) =>
        group.MapPut("/{id:guid}", async (Guid id, TriggerChange body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(id, body.AtLocal, body.TimeZoneId, body.SourceRecordId), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

    internal sealed record Command(Guid Id, string AtLocal, string TimeZoneId, string? SourceRecordId) : ICommand<CallResult<bool>>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
        {
            var schedule = ScheduleValidation.Check(instance.AtLocal, instance.TimeZoneId);
            var errors = schedule.IsValid ? [] : schedule.Errors.ToList();
            if (instance.SourceRecordId is { } record && (string.IsNullOrWhiteSpace(record) || record.Length > CreateTrigger.MaxRecordIdLength)) errors.Add("trigger.source_record_invalid");
            return Task.FromResult(errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]));
        }
    }

    internal sealed class Handler(ITriggerCallers callers, PlatformDbContext db, TimeProvider clock) : ICommandHandler<Command, CallResult<bool>>
    {
        public Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            TriggerTiming.TryParseAt(command.AtLocal, out var at);
            return TriggerMutation.ApplyAsync(callers, db, command.Id,
                trigger => trigger.Change(at, command.TimeZoneId, command.SourceRecordId?.Trim() ?? trigger.SourceRecordId, clock.GetUtcNow()), cancellationToken);
        }
    }
}

internal sealed record TriggerChange(string AtLocal, string TimeZoneId, string? SourceRecordId);
