using System.Data.Common;
using IEventLogCommitParticipant = DomusMind.Application.Abstractions.Persistence.IEventLogCommitParticipant;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Operation;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation.Persistence;

/// <summary>Preparation state and its append-only confirmation event commit in the existing event-log transaction.</summary>
internal sealed class OperationEventCommitParticipant(OperationDbContext db) : IEventLogCommitParticipant
{
    public bool Owns(IAggregateRoot aggregate) => aggregate is RepositoryPreparation or RepositoryApplication;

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
