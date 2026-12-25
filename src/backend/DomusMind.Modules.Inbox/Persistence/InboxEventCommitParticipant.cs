using System.Data.Common;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Inbox;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Inbox.Persistence;

internal sealed class InboxEventCommitParticipant(InboxDbContext db) : IEventLogCommitParticipant
{
    public bool Owns(IAggregateRoot aggregate) => aggregate is InboxItem;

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
