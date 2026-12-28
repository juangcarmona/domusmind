using System.Data.Common;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Lists;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists.Persistence;

internal sealed class ListsEventCommitParticipant(ListsDbContext db) : IEventLogCommitParticipant
{
    public bool Owns(IAggregateRoot aggregate) => aggregate is SharedList;

    public async Task SaveAsync(DbConnection connection, DbTransaction transaction, CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is null)
        {
            db.Database.SetDbConnection(connection, contextOwnsConnection: false);
            await db.Database.UseTransactionAsync(transaction, cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}
