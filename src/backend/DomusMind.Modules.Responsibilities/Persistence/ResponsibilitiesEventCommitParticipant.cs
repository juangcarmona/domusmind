using System.Data.Common;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Responsibilities;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Responsibilities.Persistence;

internal sealed class ResponsibilitiesEventCommitParticipant(ResponsibilitiesDbContext db) : IEventLogCommitParticipant
{
    public bool Owns(IAggregateRoot aggregate) => aggregate is ResponsibilityDomain;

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
