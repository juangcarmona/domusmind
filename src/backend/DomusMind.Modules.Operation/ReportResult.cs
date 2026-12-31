using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Stores what a node reported as an observation with its source, node time, core time and policy version and hash. The
/// request completes. Reporting the same result again changes nothing. A late result for an action whose lease expired
/// completes it. A result is accepted for a request that is Claimed, Expired or Queued (a reading whose lease expired goes back to the queue and may still report); a cancelled request accepts none.
/// </summary>
internal static class ReportResult
{
    public static void MapEndpoint(RouteGroupBuilder nodeGroup) =>
        nodeGroup.MapPost(NodeRoutes.Results, async (HttpContext context, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
        {
            var body = await OperationHttp.ReadNodeBody(context.Request, NodeProtocolJson.Default.NodeResult, cancellationToken);
            if (body is null)
            {
                return Results.BadRequest();
            }

            return await OperationHttp.Run(async () =>
            {
                await dispatcher.Dispatch(new Command(OperationHttp.NodeId(context), body), cancellationToken);
                return Results.Ok();
            });
        });

    private const int MaxValues = 32;
    private const int MaxText = 1000;

    internal sealed record Command(Guid NodeId, NodeResult Result) : ICommand<Done>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
        {
            var result = instance.Result;
            var valid = result is not null
                && result.Values is not null
                && result.Policy is not null
                && result.Values.Count <= MaxValues
                && result.Values.All(v => v.Key is not null && v.Value is not null && v.Key.Length <= MaxText && v.Value.Length <= (v.Key is RecipeProtocol.ReportValue or RecipeProtocol.RecipesValue ? RecipeProtocol.MaximumReportBytes : MaxText))
                && !string.IsNullOrWhiteSpace(result.Source) && result.Source.Length <= 200
                && result.Policy.Version is not null && result.Policy.Hash is not null && result.Policy.Version.Length <= 80 && result.Policy.Hash.Length <= 80
                && (result.ReasonCode?.Length ?? 0) <= 80;
            return Task.FromResult(valid ? ValidationResult.Success() : ValidationResult.Failure("result_invalid"));
        }
    }

    internal sealed class Handler(OperationDbContext db, TimeProvider time) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            var result = command.Result;
            if (!Guid.TryParse(result.RequestId, out var requestId))
            {
                throw new OperationException(OperationCodes.RequestNotFound);
            }

            var request = await db.Requests.SingleOrDefaultAsync(r => r.Id == requestId && r.NodeId == command.NodeId, cancellationToken)
                ?? throw new OperationException(OperationCodes.RequestNotFound);
            if (!string.Equals(request.IdempotencyKey, result.IdempotencyKey, StringComparison.Ordinal))
            {
                throw new OperationException(OperationCodes.IdempotencyKeyMismatch);
            }

            if (request.State == RequestState.Completed)
            {
                return Done.Instance;
            }

            if (request.State == RequestState.Cancelled)
            {
                throw new OperationException(OperationCodes.RequestNotFound);
            }

            var now = time.GetUtcNow();
            request.State = RequestState.Completed;
            request.Outcome = result.Status.ToString();
            request.CompletedAt = now;
            request.LeaseUntil = null;
            db.Observations.Add(new Observation
            {
                Id = Guid.NewGuid(),
                NodeId = command.NodeId,
                CapabilityId = request.CapabilityId,
                RequestId = request.Id,
                ValueJson = JsonSerializer.Serialize(result.Values),
                Source = result.Source,
                ObservedAt = result.ObservedAt,
                ReceivedAt = now,
                Status = result.Status.ToString(),
                ReasonCode = result.ReasonCode,
                PolicyVersion = result.Policy.Version,
                PolicyHash = result.Policy.Hash
            });
            var node = await db.Nodes.SingleAsync(n => n.Id == command.NodeId, cancellationToken);
            node.LastSeenAt = now;
            await db.SaveChangesAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
