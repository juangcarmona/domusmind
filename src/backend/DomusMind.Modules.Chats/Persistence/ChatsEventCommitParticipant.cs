using System.Data.Common;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Chats;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Chats.Persistence;

internal sealed class ChatsEventCommitParticipant(ChatsDbContext db) : IEventLogCommitParticipant
{
    public bool Owns(IAggregateRoot aggregate) => aggregate is ChatThread or ChatMessage;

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
