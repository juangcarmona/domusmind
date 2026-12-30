using RepositoryPreparationConfirmed = DomusMind.Domain.Operation.Events.RepositoryPreparationConfirmed;
using RepositoryApplicationConfirmed = DomusMind.Domain.Operation.Events.RepositoryApplicationConfirmed;
using System.Data.Common;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Persistence;

/// <summary>Enlist the queue before dispatch so failure rolls back the confirmation and queued work together.</summary>
internal sealed class PreparationQueueCommitParticipant(PlatformDbContext db) : IEventLogCommitParticipant
{
    public bool Owns(IAggregateRoot aggregate) => aggregate.DomainEvents.Any(e => e is RepositoryPreparationConfirmed or RepositoryApplicationConfirmed);

    public async Task SaveAsync(DbConnection connection, DbTransaction transaction, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            db.Database.SetDbConnection(connection, contextOwnsConnection: false);
            await db.Database.UseTransactionAsync(transaction, ct);
        }
        await db.SaveChangesAsync(ct);
    }
}
