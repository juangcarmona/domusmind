using System.Diagnostics;
using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.HouseholdAssets.Persistence;
using DomusMind.Domain.HouseholdAssets;
using EventLogRecord = DomusMind.Infrastructure.Persistence.EventLogEntry;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DomusMind.Infrastructure.Events;

public sealed class EventLogWriter : IEventLogWriter
{
    private readonly DomusMindDbContext _dbContext;
    private readonly HouseholdAssetsDbContext? _assets;
    private readonly IDomainEventDispatcher? _domainEventDispatcher;
    private readonly IEnumerable<IEventLogCommitParticipant> _participants;

    public EventLogWriter(
        DomusMindDbContext dbContext,
        IDomainEventDispatcher? domainEventDispatcher = null,
        IEnumerable<IEventLogCommitParticipant>? participants = null,
        HouseholdAssetsDbContext? assets = null)
    {
        _dbContext = dbContext;
        _domainEventDispatcher = domainEventDispatcher;
        _participants = participants ?? [];
        _assets = assets;
    }

    public async Task WriteAsync(
        IReadOnlyCollection<IAggregateRoot> aggregates,
        CancellationToken cancellationToken = default)
    {
        if (aggregates.Count == 0 || aggregates.All(aggregate => aggregate.DomainEvents.Count == 0))
        {
            return;
        }

        var entries = aggregates
            .SelectMany(aggregate => aggregate.DomainEvents.Select(domainEvent => ToEntry(aggregate, domainEvent)))
            .ToList();

        var domainEvents = entries.Count == 0
            ? Array.Empty<IDomainEvent>()
            : aggregates.SelectMany(aggregate => aggregate.DomainEvents).ToArray();
        var activeParticipants = _participants.Where(p => aggregates.Any(p.Owns)).ToArray();
        var ownsTransaction = (_domainEventDispatcher is not null || activeParticipants.Length > 0)
            && _dbContext.Database.IsRelational()
            && _dbContext.Database.CurrentTransaction is null;
        var transaction = ownsTransaction
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        try
        {
            if (activeParticipants.Length > 0)
            {
                var current = _dbContext.Database.CurrentTransaction
                    ?? throw new InvalidOperationException("Module event commits require a core transaction.");
                foreach (var participant in activeParticipants)
                    await participant.SaveAsync(_dbContext.Database.GetDbConnection(),
                        current.GetDbTransaction(), cancellationToken);
            }
            if (aggregates.Any(aggregate => aggregate is Asset or AssetLocation))
            {
                if (_assets is null) throw new InvalidOperationException("HouseholdAssetsDbContext is required for asset events.");
                await _assets.SaveChangesAsync(cancellationToken);
            }
            _dbContext.EventLog.AddRange(entries);
            await _dbContext.SaveChangesAsync(cancellationToken);

            if (_domainEventDispatcher is not null)
            {
                // Clear this persisted batch before dispatch: handlers can write new events
                // for the same tracked aggregate, and must not redispatch this batch.
                foreach (var aggregate in aggregates)
                    aggregate.ClearDomainEvents();

                await _domainEventDispatcher.Dispatch(domainEvents, cancellationToken);
            }

            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            if (transaction is not null)
                await transaction.RollbackAsync(CancellationToken.None);

            throw;
        }
        finally
        {
            if (transaction is not null)
                await transaction.DisposeAsync();
        }
    }

    private static EventLogRecord ToEntry(IAggregateRoot aggregate, IDomainEvent domainEvent)
    {
        var activity = Activity.Current;
        var aggregateType = aggregate.GetType();

        return new EventLogRecord
        {
            EventId = Guid.NewGuid(),
            EventType = domainEvent.GetType().Name,
            AggregateType = aggregateType.Name,
            AggregateId = aggregate.AggregateId.ToString("D"),
            Module = InferModule(aggregateType.Namespace),
            OccurredAtUtc = domainEvent.OccurredAtUtc,
            Version = domainEvent.Version,
            PayloadJson = JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),
            CorrelationId = activity?.IdFormat == ActivityIdFormat.W3C ? activity.TraceId.ToString() : null,
            CausationId = activity?.IdFormat == ActivityIdFormat.W3C ? activity.SpanId.ToString() : null
        };
    }

    private static string InferModule(string? aggregateNamespace)
    {
        if (string.IsNullOrWhiteSpace(aggregateNamespace))
        {
            return "unknown";
        }

        var segments = aggregateNamespace.Split('.');
        return segments.Length > 2 && segments[0] == "DomusMind" && segments[1] == "Domain"
            ? segments[2]
            : "unknown";
    }
}
